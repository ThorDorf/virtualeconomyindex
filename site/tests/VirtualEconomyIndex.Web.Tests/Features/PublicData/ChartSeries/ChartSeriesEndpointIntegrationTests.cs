using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using Testcontainers.MySql;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Data.Seeding;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.PublicData.ChartSeries;

/// <summary>
/// The Web host against MySQL 8.4 in a container with the sample data set (anchored at the current time): every route, the
/// 404 cases, the 90 day limit, the cache header and the absence of a cookie.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ChartSeriesEndpointIntegrationTests : IAsyncLifetime, IDisposable
{
    private const string DatabaseName = "virtualeconomyindex";
    private const string RootPassword = "chart-series-endpoint";
    private const string ItemPath = "/data/chart-series/cs2/items/ak-47-redline/field-tested.json";
    private const string CasePath = "/data/chart-series/cs2/cases/kilowatt-case.json";

    private readonly MySqlContainer container = new MySqlBuilder("mysql:8.4")
        .WithDatabase(DatabaseName)
        .WithUsername("root")
        .WithPassword(RootPassword)
        .WithCommand("--character-set-server=utf8mb4", "--collation-server=utf8mb4_0900_ai_ci")
        .Build();

    private string connectionString = string.Empty;
    private string indexPath = string.Empty;
    private HostingWebApplicationFactory? factory;

    public async Task InitializeAsync()
    {
        await container.StartAsync();
        connectionString = $"Server={container.Hostname};Port={container.GetMappedPublicPort(MySqlBuilder.MySqlPort)};Database={DatabaseName};User ID=root;Password={RootPassword}";
        factory = new HostingWebApplicationFactory(connectionString, new Dictionary<string, string?> { ["Database:MigrateAtStart"] = "true" });

        using var warmUp = factory.CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        var now = DateTime.UtcNow;
        await scope.ServiceProvider.GetRequiredService<SampleDataSeeder>()
            .SeedAsync(new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, DateTimeKind.Utc), CancellationToken.None);
        await InsertVariantPageStateAsync();
        var indexes = await scope.ServiceProvider.GetRequiredService<IIndexListQuery>().GetAsync(CancellationToken.None);
        indexPath = $"/data/chart-series/indexes/{indexes.Indexes[0].Slug}.json";
    }

    public async Task DisposeAsync() => await container.DisposeAsync();

    public void Dispose() => factory?.Dispose();

    private static JsonElement[] Series(string body) =>
        JsonDocument.Parse(body).RootElement.GetProperty("series").EnumerateArray().ToArray();

    private static void AssertOldestFirstAndWithinDays(JsonElement line, int days)
    {
        var times = line.GetProperty("points").EnumerateArray()
            .Select(point => DateOnly.ParseExact(point.GetProperty("time").GetString()!, "yyyy-MM-dd"))
            .ToList();
        Assert.NotEmpty(times);
        Assert.Equal(times.Order().ToList(), times);
        Assert.True(times[0] >= DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-days), $"The oldest point {times[0]} is older than {days} days.");
    }

    [Fact]
    public async Task The_item_route_answers_one_reference_price_series_with_the_cache_header_and_no_cookie()
    {
        using var client = factory!.CreateClient();
        using var response = await client.GetAsync(ItemPath);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("public, max-age=60, s-maxage=300, stale-while-revalidate=86400", response.Headers.CacheControl?.ToString());
        Assert.False(response.Headers.Contains("Set-Cookie"));
        var series = Series(body);
        var line = Assert.Single(series);
        Assert.Equal("Reference price", line.GetProperty("name").GetString());
        Assert.Equal(0, line.GetProperty("slot").GetInt32());
        AssertOldestFirstAndWithinDays(line, 90);
    }

    [Theory]
    [InlineData("7-days", 7)]
    [InlineData("30-days", 30)]
    [InlineData("90-days", 90)]
    public async Task A_free_range_limits_the_points_to_its_days(string range, int days)
    {
        using var client = factory!.CreateClient();
        using var response = await client.GetAsync($"{ItemPath}?range={range}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertOldestFirstAndWithinDays(Assert.Single(Series(await response.Content.ReadAsStringAsync())), days);
    }

    [Fact]
    public async Task The_case_route_answers_the_case_price_in_slot_zero_and_the_expected_value_in_slot_one()
    {
        using var client = factory!.CreateClient();
        using var response = await client.GetAsync(CasePath);
        var series = Series(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("public, max-age=60, s-maxage=300, stale-while-revalidate=86400", response.Headers.CacheControl?.ToString());
        Assert.Equal(2, series.Length);
        Assert.Equal(["Case price", "Expected value"], series.Select(line => line.GetProperty("name").GetString()));
        Assert.Equal([0, 1], series.Select(line => line.GetProperty("slot").GetInt32()));
        foreach (var line in series)
        {
            AssertOldestFirstAndWithinDays(line, 90);
        }
    }

    [Fact]
    public async Task The_index_route_answers_one_series_with_the_index_cache_header()
    {
        using var client = factory!.CreateClient();
        using var response = await client.GetAsync(indexPath);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("public, max-age=60, s-maxage=300", response.Headers.CacheControl?.ToString());
        Assert.False(response.Headers.Contains("Set-Cookie"));
        AssertOldestFirstAndWithinDays(Assert.Single(Series(body)), 90);
    }

    [Theory]
    [InlineData("?range=1-year")]
    [InlineData("?range=all")]
    [InlineData("?range=14-days")]
    [InlineData("?range=7-days&range=30-days")]
    public async Task A_range_that_is_not_free_is_a_404_on_every_route(string query)
    {
        using var client = factory!.CreateClient();

        foreach (var path in new[] { ItemPath, CasePath, indexPath })
        {
            using var response = await client.GetAsync(path + query);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }

    [Theory]
    [InlineData("/data/chart-series/cs2/items/ak-47-redline/no-such-variant.json")]
    [InlineData("/data/chart-series/cs2/items/no-such-item/field-tested.json")]
    [InlineData("/data/chart-series/cs2/cases/no-such-case.json")]
    [InlineData("/data/chart-series/indexes/no-such-index.json")]
    [InlineData("/data/chart-series/no-such-game/items/ak-47-redline/field-tested.json")]
    public async Task A_missing_entity_is_a_404(string path)
    {
        using var client = factory!.CreateClient();
        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_page_whose_index_state_is_hidden_is_a_404()
    {
        await ExecuteAsync("UPDATE page_index_states SET state = 'Hidden' WHERE page_type = 'Variant'");
        try
        {
            using var hiddenFactory = new HostingWebApplicationFactory(connectionString);
            using var client = hiddenFactory.CreateClient();
            using var response = await client.GetAsync(ItemPath);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
        finally
        {
            await ExecuteAsync("UPDATE page_index_states SET state = 'Indexable' WHERE page_type = 'Variant'");
        }
    }

    /// <summary>
    /// The sample data set writes no index state for variants, and <c>IVariantPageQuery</c> reads a missing row as
    /// <c>Hidden</c>; the test releases the pinned variant the way the release job will.
    /// </summary>
    private Task InsertVariantPageStateAsync() => ExecuteAsync(
        """
        INSERT INTO page_index_states (created_at_utc, page_type, game_identifier, entity_identifier, url_path, state, passes_data_quality, release_priority, content_changed_at_utc)
        SELECT UTC_TIMESTAMP(), 'Variant', item.game_identifier, variant.identifier, '/cs2/items/ak-47-redline/field-tested/', 'Indexable', 1, 0, UTC_TIMESTAMP()
        FROM item_variants AS variant
        INNER JOIN items AS item ON item.identifier = variant.item_identifier
        WHERE item.slug = 'ak-47-redline' AND variant.slug = 'field-tested'
        """);

    private async Task ExecuteAsync(string commandText)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Only constant statements of this class are passed in.
        command.CommandText = commandText;
#pragma warning restore CA2100
        Assert.True(await command.ExecuteNonQueryAsync() > 0);
    }
}
