using System.Net;
using System.Text.Json;
using Testcontainers.MySql;
using VirtualEconomyIndex.Data.Seeding;
using VirtualEconomyIndex.Web.Features.PublicData.SearchSuggestions;
using VirtualEconomyIndex.Web.Tests.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace VirtualEconomyIndex.Web.Tests.Features.PublicData.SearchSuggestions;

/// <summary>
/// The Web host against MySQL 8.4 in a container with the sample data set: the grouped answer for a known name, the no-query
/// cases, the response shape and the headers.
/// </summary>
[Trait("Category", "Integration")]
public sealed class SearchSuggestionsEndpointIntegrationTests : IAsyncLifetime, IDisposable
{
    private const string DatabaseName = "virtualeconomyindex";
    private const string RootPassword = "search-suggestions-endpoint";

    private readonly MySqlContainer container = new MySqlBuilder("mysql:8.4")
        .WithDatabase(DatabaseName)
        .WithUsername("root")
        .WithPassword(RootPassword)
        .WithCommand("--character-set-server=utf8mb4", "--collation-server=utf8mb4_0900_ai_ci")
        .Build();

    private HostingWebApplicationFactory? factory;

    public async Task InitializeAsync()
    {
        await container.StartAsync();
        var connectionString = $"Server={container.Hostname};Port={container.GetMappedPublicPort(MySqlBuilder.MySqlPort)};Database={DatabaseName};User ID=root;Password={RootPassword}";
        factory = new HostingWebApplicationFactory(connectionString, new Dictionary<string, string?> { ["Database:MigrateAtStart"] = "true" });

        using var warmUp = factory.CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        var now = DateTime.UtcNow;
        await scope.ServiceProvider.GetRequiredService<SampleDataSeeder>()
            .SeedAsync(new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, DateTimeKind.Utc), CancellationToken.None);
    }

    public async Task DisposeAsync()
    {
        Dispose();
        await container.DisposeAsync();
    }

    public void Dispose()
    {
        factory?.Dispose();
        factory = null;
    }


    /// <summary>
    /// HttpClient re-serialises a parsed Cache-Control value in its own order ("no-store, private"), so the directives are
    /// compared as a set: private and no-store, nothing public.
    /// </summary>
    private static void AssertPrivateNoStore(HttpResponseMessage response)
    {
        var cacheControl = response.Headers.CacheControl;
        Assert.NotNull(cacheControl);
        Assert.True(cacheControl.Private);
        Assert.True(cacheControl.NoStore);
        Assert.False(cacheControl.Public);
        Assert.Null(cacheControl.MaxAge);
    }

    [Fact]
    public async Task A_known_name_gives_the_sample_item_in_the_items_group_with_the_documented_shape_and_headers()
    {
        using var client = factory!.CreateClient();

        using var response = await client.GetAsync(SearchSuggestionsEndpointModule.Path + "?q=redline");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        AssertPrivateNoStore(response);
        Assert.False(response.Headers.Contains("Set-Cookie"));

        using var document = JsonDocument.Parse(body);
        Assert.Equal(["groups"], document.RootElement.EnumerateObject().Select(property => property.Name));
        var items = document.RootElement.GetProperty("groups").EnumerateArray().First();
        Assert.Equal("items", items.GetProperty("type").GetString());
        Assert.Equal(["type", "options"], items.EnumerateObject().Select(property => property.Name));

        var option = items.GetProperty("options").EnumerateArray().First();
        Assert.Equal(["name", "url", "imageUrl", "priceText"], option.EnumerateObject().Select(property => property.Name));
        Assert.Contains("Redline", option.GetProperty("name").GetString());
        Assert.StartsWith("/cs2/items/", option.GetProperty("url").GetString());
    }

    [Fact]
    public async Task A_total_of_options_never_exceeds_the_maximum()
    {
        using var client = factory!.CreateClient();

        using var response = await client.GetAsync(SearchSuggestionsEndpointModule.Path + "?q=case");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        var total = document.RootElement.GetProperty("groups").EnumerateArray()
            .Sum(group => group.GetProperty("options").GetArrayLength());
        Assert.InRange(total, 1, 8);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a")]
    [InlineData("   a  ")]
    [InlineData("%")]
    public async Task Short_or_missing_text_gives_no_groups(string query)
    {
        using var client = factory!.CreateClient();

        using var response = await client.GetAsync(SearchSuggestionsEndpointModule.Path + "?q=" + Uri.EscapeDataString(query));
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, document.RootElement.GetProperty("groups").GetArrayLength());
        AssertPrivateNoStore(response);
    }

    [Fact]
    public async Task Text_over_80_characters_gives_no_groups()
    {
        using var client = factory!.CreateClient();

        using var response = await client.GetAsync(SearchSuggestionsEndpointModule.Path + "?q=" + new string('x', 81));
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(0, document.RootElement.GetProperty("groups").GetArrayLength());
    }
}
