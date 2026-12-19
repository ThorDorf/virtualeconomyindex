using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Data.Tests.Writers.HourlyRollupWriter;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Writers.CrawlerHitWriter;

#pragma warning disable CA2100 // Every statement is a constant of this test class; parameters carry the values.
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CrawlerHitWriterTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateOnly Day = new(2027, 2, 3);

    public async Task InitializeAsync() => await DeleteTestRowsAsync();

    public async Task DisposeAsync()
    {
        await DeleteTestRowsAsync();
        await fixture.ResetAsync();
    }

    [Fact]
    public async Task A_first_add_inserts_the_row()
    {
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<ICrawlerHitWriter>();

        await writer.AddAsync([Aggregate("TestFirst", requestCount: 10, median: 100, percentile: 300, bytes: 5000)], CancellationToken.None);

        var row = await ReadRowAsync("TestFirst");
        Assert.Equal((10, 100, 300, 5000L), row);
    }

    [Fact]
    public async Task A_second_add_for_the_same_key_merges_counts_median_and_percentile()
    {
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<ICrawlerHitWriter>();

        await writer.AddAsync([Aggregate("TestMerge", requestCount: 10, median: 100, percentile: 400, bytes: 1000)], CancellationToken.None);
        await writer.AddAsync([Aggregate("TestMerge", requestCount: 30, median: 200, percentile: 350, bytes: 2500)], CancellationToken.None);

        var row = await ReadRowAsync("TestMerge");
        Assert.Equal((40, 175, 400, 3500L), row);
    }

    [Fact]
    public async Task A_larger_new_percentile_replaces_the_stored_one()
    {
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<ICrawlerHitWriter>();

        await writer.AddAsync([Aggregate("TestPercentile", percentile: 300)], CancellationToken.None);
        await writer.AddAsync([Aggregate("TestPercentile", percentile: 900)], CancellationToken.None);

        Assert.Equal(900, (await ReadRowAsync("TestPercentile")).Percentile95);
    }

    [Fact]
    public async Task One_thousand_five_hundred_aggregates_are_written_in_two_statements()
    {
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<ICrawlerHitWriter>();
        var aggregates = Enumerable.Range(0, 1500)
            .Select(index => Aggregate("TestBulk" + index.ToString(CultureInfo.InvariantCulture)))
            .ToArray();
        using var counter = new MySqlCommandCounter();

        await counter.Measure(async () =>
        {
            await writer.AddAsync(aggregates, CancellationToken.None);
            return 0;
        });

        var inserts = counter.CommandTexts.Where(text => text.TrimStart().StartsWith("INSERT INTO crawler_hits_daily", StringComparison.Ordinal)).ToArray();
        Assert.Equal(2, inserts.Length);
        Assert.Equal(1500L, await ScalarAsync("SELECT COUNT(*) FROM crawler_hits_daily WHERE crawler_name LIKE 'TestBulk%'"));
    }

    [Fact]
    public async Task The_same_call_twice_doubles_the_counts()
    {
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<ICrawlerHitWriter>();
        CrawlerHitAggregate[] aggregates = [Aggregate("TestTwice", requestCount: 7, bytes: 70)];

        await writer.AddAsync(aggregates, CancellationToken.None);
        await writer.AddAsync(aggregates, CancellationToken.None);

        var row = await ReadRowAsync("TestTwice");
        Assert.Equal(14, row.RequestCount);
        Assert.Equal(140L, row.ResponseBytes);
    }

    [Fact]
    public async Task An_aggregate_with_a_request_count_below_one_is_skipped()
    {
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<ICrawlerHitWriter>();

        await writer.AddAsync([Aggregate("TestSkipped", requestCount: 0)], CancellationToken.None);

        Assert.Equal(0L, await ScalarAsync("SELECT COUNT(*) FROM crawler_hits_daily WHERE crawler_name = 'TestSkipped'"));
    }

    [Fact]
    public async Task A_crawler_name_of_51_characters_throws_before_anything_is_written()
    {
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<ICrawlerHitWriter>();

        await Assert.ThrowsAsync<ArgumentException>(() => writer.AddAsync(
            [Aggregate("TestValid"), Aggregate("Test" + new string('x', 47))],
            CancellationToken.None));

        Assert.Equal(0L, await ScalarAsync("SELECT COUNT(*) FROM crawler_hits_daily WHERE crawler_name LIKE 'Test%'"));
    }

    [Fact]
    public async Task A_page_type_longer_than_the_column_throws()
    {
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<ICrawlerHitWriter>();

        await Assert.ThrowsAsync<ArgumentException>(() => writer.AddAsync(
            [Aggregate("TestPageType") with { PageType = new string('p', 33) }],
            CancellationToken.None));
    }

    [Fact]
    public async Task GetPageTypes_returns_a_known_path_and_leaves_out_an_unknown_one()
    {
        var (path, pageType) = await ReadSamplePageAsync();
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<ICrawlerHitWriter>();

        var found = await writer.GetPageTypesAsync([path, "/test-unknown-path/", path], CancellationToken.None);

        Assert.Single(found);
        Assert.Equal(pageType, found[path]);
    }

    [Fact]
    public async Task GetPageTypes_compares_ordinally()
    {
        var (path, _) = await ReadSamplePageAsync();
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<ICrawlerHitWriter>();

        var found = await writer.GetPageTypesAsync([path.ToUpperInvariant() + "x", path.ToUpperInvariant()], CancellationToken.None);

        Assert.DoesNotContain(path, found.Keys);
    }

    [Fact]
    public async Task GetPageTypes_with_no_paths_sends_no_statement()
    {
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<ICrawlerHitWriter>();
        using var counter = new MySqlCommandCounter();

        var found = await counter.Measure(() => writer.GetPageTypesAsync([], CancellationToken.None));

        Assert.Empty(found);
        Assert.Empty(counter.CommandTexts);
    }

    [Fact]
    public async Task AdvanceLastCrawled_sets_a_null_value_moves_forward_and_never_backwards()
    {
        var (path, _) = await ReadSamplePageAsync();
        await ExecuteAsync("UPDATE page_index_states SET last_crawled_at_utc = NULL WHERE url_path = @path", ("@path", path));
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<ICrawlerHitWriter>();
        var first = new DateTime(2027, 2, 3, 10, 0, 0, 900, DateTimeKind.Utc);

        await writer.AdvanceLastCrawledAsync([new CrawledPage(path, first), new CrawledPage("/test-unknown-path/", first)], CancellationToken.None);
        Assert.Equal(new DateTime(2027, 2, 3, 10, 0, 0), await ReadLastCrawledAsync(path));

        await writer.AdvanceLastCrawledAsync([new CrawledPage(path, first.AddHours(2))], CancellationToken.None);
        Assert.Equal(new DateTime(2027, 2, 3, 12, 0, 0), await ReadLastCrawledAsync(path));

        await writer.AdvanceLastCrawledAsync([new CrawledPage(path, first.AddDays(-1))], CancellationToken.None);
        Assert.Equal(new DateTime(2027, 2, 3, 12, 0, 0), await ReadLastCrawledAsync(path));
        Assert.Equal(0L, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE url_path = '/test-unknown-path/'"));
    }

    [Fact]
    public async Task AdvanceLastCrawled_with_a_path_twice_in_one_call_uses_the_newest_time()
    {
        var (path, _) = await ReadSamplePageAsync();
        await ExecuteAsync("UPDATE page_index_states SET last_crawled_at_utc = NULL WHERE url_path = @path", ("@path", path));
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<ICrawlerHitWriter>();
        var early = new DateTime(2027, 2, 3, 8, 0, 0, DateTimeKind.Utc);

        await writer.AdvanceLastCrawledAsync([new CrawledPage(path, early.AddHours(3)), new CrawledPage(path, early)], CancellationToken.None);

        Assert.Equal(new DateTime(2027, 2, 3, 11, 0, 0), await ReadLastCrawledAsync(path));
    }

    [Fact]
    public async Task The_records_have_no_client_address_user_agent_or_query_string_field()
    {
        string[] forbidden = ["address", "agent", "query", "client", "header"];
        var propertyNames = typeof(CrawlerHitAggregate).GetProperties().Concat(typeof(CrawledPage).GetProperties())
            .Select(property => property.Name.ToLowerInvariant())
            .ToArray();

        Assert.DoesNotContain(propertyNames, name => forbidden.Any(name.Contains));
        await Task.CompletedTask;
    }

    private static CrawlerHitAggregate Aggregate(string crawlerName, int requestCount = 1, int median = 100, int percentile = 200, long bytes = 1000) =>
        new(Day, crawlerName, "Item", 200, requestCount, median, percentile, bytes);

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddCrawlerHitWriter(fixture.SampleConfiguration));

    private async Task<(int RequestCount, int Median, int Percentile95, long ResponseBytes)> ReadRowAsync(string crawlerName)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT request_count, median_response_milliseconds, percentile_95_response_milliseconds, response_bytes "
            + "FROM crawler_hits_daily WHERE hit_date = @day AND crawler_name = @crawlerName AND page_type = 'Item' AND status_code = 200",
            connection);
        command.Parameters.AddWithValue("@day", Day.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@crawlerName", crawlerName);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        return (reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetInt64(3));
    }

    private async Task<(string Path, string PageType)> ReadSamplePageAsync()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand("SELECT url_path, page_type FROM page_index_states ORDER BY identifier LIMIT 1", connection);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync(), "The sample data has no page_index_states row.");
        return (reader.GetString(0), reader.GetString(1));
    }

    private async Task<DateTime?> ReadLastCrawledAsync(string path)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand("SELECT last_crawled_at_utc FROM page_index_states WHERE url_path = @path", connection);
        command.Parameters.AddWithValue("@path", path);
        var value = await command.ExecuteScalarAsync();
        return value is DateTime time ? time : null;
    }

    private Task DeleteTestRowsAsync() => ExecuteAsync("DELETE FROM crawler_hits_daily WHERE crawler_name LIKE 'Test%'");

    private async Task ExecuteAsync(string commandText, params (string Name, object Value)[] parameters)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(commandText, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync();
    }

    private async Task<long> ScalarAsync(string commandText)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(commandText, connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }
}
