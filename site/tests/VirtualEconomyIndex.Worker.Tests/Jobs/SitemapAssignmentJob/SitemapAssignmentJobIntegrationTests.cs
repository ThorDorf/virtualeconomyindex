using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.SitemapAssignmentJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.SitemapAssignmentJob.SitemapAssignmentJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.SitemapAssignmentJob;

/// <summary>
/// ING-042 rule 13 integration tests: the job and its SQL against MySQL 8.4 with the launch schema and the sample data set anchored at
/// 2027-01-01 12:00. Each test starts from a freshly loaded sample data set; the job runs at 05:30 of that day, so yesterday is 2026-12-31.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class SitemapAssignmentJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime RunTime = new(2027, 1, 1, 5, 30, 0, DateTimeKind.Utc);

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task RunningTheJobTwiceOnTheSampleDataChangesNoRowTheSecondTime()
    {
        await RunJobAsync(RunTime);
        var checksum = await ChecksumAsync("page_index_states");
        var eventCount = await ScalarAsync("SELECT COUNT(*) FROM cache_invalidation_events");

        await RunJobAsync(RunTime.AddMinutes(5));

        Assert.Equal(checksum, await ChecksumAsync("page_index_states"));
        Assert.Equal(eventCount, await ScalarAsync("SELECT COUNT(*) FROM cache_invalidation_events"));
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE state = 'Indexable' AND sitemap_file_name IS NULL"));
    }

    [Fact]
    public async Task TenThousandAndOnePagesOfOneSectionAndCohortGiveParts1And2()
    {
        await ExecuteAsync("DELETE FROM page_index_states");
        await InsertManyItemPagesAsync(10001, cohortNumber: 2, state: "Indexable");

        await RunJobAsync(RunTime);

        Assert.Equal(10000, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE sitemap_file_name = 'cs2-items-cohort-02-1'"));
        Assert.Equal(1, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE sitemap_file_name = 'cs2-items-cohort-02-2'"));
        Assert.Equal("cs2-items-cohort-02-2", await StringAsync("SELECT sitemap_file_name FROM page_index_states ORDER BY identifier DESC LIMIT 1"));
        Assert.Equal(1, await ScalarAsync("SELECT COUNT(*) FROM cache_invalidation_events WHERE tag = 'sitemap' AND purges_edge = 1"));
    }

    [Fact]
    public async Task APageThatBecameNoIndexKeepsItsNameAndAnAssignedNameIsNeverOverwritten()
    {
        await ExecuteAsync("DELETE FROM page_index_states");
        await InsertManyItemPagesAsync(2, cohortNumber: null, state: "Indexable");
        await RunJobAsync(RunTime);
        var firstName = await StringAsync("SELECT sitemap_file_name FROM page_index_states ORDER BY identifier LIMIT 1");
        await ExecuteAsync("UPDATE page_index_states SET state = 'NoIndex' WHERE identifier = (SELECT first_page.identifier FROM (SELECT MIN(identifier) AS identifier FROM page_index_states) AS first_page)");
        var identifier = await ScalarAsync("SELECT MIN(identifier) FROM page_index_states");

        await RunJobAsync(RunTime.AddHours(1));
        await using var scope = await CreateStoreAsync();
        var overwritten = await scope.Store.AssignAsync([new SitemapAssignment((int)identifier, "something-else-9")], CancellationToken.None);

        Assert.Equal("cs2-items-1", firstName);
        Assert.Equal(0, overwritten);
        Assert.Equal(firstName, await StringAsync("SELECT sitemap_file_name FROM page_index_states ORDER BY identifier LIMIT 1"));
    }

    [Fact]
    public async Task TheSectionsAndCohortsOfTheFragmentAreAppliedToRealRows()
    {
        await ExecuteAsync("DELETE FROM page_index_states");
        await ExecuteAsync("INSERT INTO content_pages (identifier, created_at_utc, content_type, source_path, url_path, title, description, updated_on, is_draft, content_hash) VALUES "
            + "(990001, '2027-01-01 00:00:00', 'Article', 'content/a.md', '/learn/a/', 'A', 'A', '2027-01-01', 0, REPEAT('0', 64)), "
            + "(990002, '2027-01-01 00:00:00', 'Legal', 'content/b.md', '/legal/b/', 'B', 'B', '2027-01-01', 0, REPEAT('1', 64))");
        await InsertPageAsync("Item", "cs2", cohortNumber: 1, "/p/1/");
        await InsertPageAsync("Container", "cs2", cohortNumber: 2, "/p/2/");
        await InsertPageAsync("Static", null, cohortNumber: null, "/p/3/");
        await InsertPageAsync("Content", null, cohortNumber: null, "/p/4/", entityIdentifier: 990001);
        await InsertPageAsync("Content", null, cohortNumber: null, "/p/5/", entityIdentifier: 990002);
        await InsertPageAsync("Index", null, cohortNumber: null, "/p/6/");
        await InsertPageAsync("Item", null, cohortNumber: 1, "/p/7/");

        await RunJobAsync(RunTime);

        Assert.Equal(
            ["cs2-items-cohort-01-1", "cs2-cases-cohort-02-1", "static-1", "learn-1", "static-1", "indexes-1", null],
            await StringsAsync("SELECT sitemap_file_name FROM page_index_states ORDER BY identifier"));
    }

    [Fact]
    public async Task ANewPageFillsThePartThatIsAlreadyStartedBeforeANewOneBegins()
    {
        await ExecuteAsync("DELETE FROM page_index_states");
        await InsertPageAsync("Item", "cs2", cohortNumber: 1, "/p/1/");
        await RunJobAsync(RunTime);
        await InsertPageAsync("Item", "cs2", cohortNumber: 1, "/p/2/");

        await RunJobAsync(RunTime.AddDays(1));

        Assert.Equal(["cs2-items-cohort-01-1", "cs2-items-cohort-01-1"], await StringsAsync("SELECT sitemap_file_name FROM page_index_states ORDER BY identifier"));
    }

    [Fact]
    public async Task AnUnchangedCloseLeavesTheModifiedTimeAndAChangedCloseSetsItOnceHoweverOftenTheJobRuns()
    {
        var variant = await DefaultVariantOfAsync("ak-47-redline");
        await SetDailyValueAsync(variant, "2026-12-30", 31.65m, 5);
        await SetDailyValueAsync(variant, "2026-12-31", 31.65m, 5);
        await ExecuteAsync("UPDATE page_index_states SET content_changed_at_utc = '2026-12-01 00:00:00'");

        await RunJobAsync(RunTime);
        Assert.Equal("2026-12-01 00:00:00", await ItemPageTimeAsync("ak-47-redline"));

        await SetDailyValueAsync(variant, "2026-12-31", 32.10m, 5);
        await RunJobAsync(RunTime);
        Assert.Equal("2027-01-01 00:00:00", await ItemPageTimeAsync("ak-47-redline"));
        var checksum = await ChecksumAsync("page_index_states");

        await RunJobAsync(RunTime.AddHours(2));
        await RunJobAsync(RunTime.AddHours(6));

        Assert.Equal("2027-01-01 00:00:00", await ItemPageTimeAsync("ak-47-redline"));
        Assert.Equal(checksum, await ChecksumAsync("page_index_states"));
    }

    [Fact]
    public async Task AChangedMarketplaceCountAloneMovesTheModifiedTimeOfThePageAndOfItsVariantPages()
    {
        var variant = await DefaultVariantOfAsync("ak-47-redline");
        await SetDailyValueAsync(variant, "2026-12-30", 31.65m, 5);
        await SetDailyValueAsync(variant, "2026-12-31", 31.65m, 6);
        await InsertPageAsync("Variant", "cs2", cohortNumber: 1, "/p/variant-of-the-default/", entityIdentifier: (int)variant);
        await ExecuteAsync("UPDATE page_index_states SET content_changed_at_utc = '2026-12-01 00:00:00'");

        await RunJobAsync(RunTime);

        Assert.Equal("2027-01-01 00:00:00", await ItemPageTimeAsync("ak-47-redline"));
        Assert.Equal(
            "2027-01-01 00:00:00",
            await StringAsync($"SELECT DATE_FORMAT(content_changed_at_utc, '%Y-%m-%d %H:%i:%s') FROM page_index_states WHERE page_type = 'Variant' AND entity_identifier = {variant}"));
    }

    [Fact]
    public async Task OnlyPricePagesAreTouchedByTheModifiedTimeRule()
    {
        await ExecuteAsync("UPDATE page_index_states SET content_changed_at_utc = '2026-12-01 00:00:00'");
        await ExecuteAsync("UPDATE reference_price_daily SET close_price = close_price + 1 WHERE price_date = '2026-12-31'");

        await RunJobAsync(RunTime);

        Assert.Equal(
            0,
            await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE page_type NOT IN ('Item', 'Variant', 'Container') AND content_changed_at_utc <> '2026-12-01 00:00:00'"));
        Assert.True(await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE page_type IN ('Item', 'Variant', 'Container') AND content_changed_at_utc = '2027-01-01 00:00:00'") > 0);
    }

    [Fact]
    public async Task SmallBatchesOverSeveralCallsGiveTheSameRowsAsOneCall()
    {
        await ExecuteAsync("UPDATE page_index_states SET sitemap_file_name = NULL");
        await ExecuteAsync("UPDATE page_index_states SET content_changed_at_utc = '2026-12-01 00:00:00'");
        await ExecuteAsync("UPDATE reference_price_daily SET close_price = close_price + 1 WHERE price_date = '2026-12-31'");
        await RunJobAsync(RunTime);
        var oneCall = await ChecksumAsync("page_index_states");
        await ExecuteAsync("UPDATE page_index_states SET sitemap_file_name = NULL");
        await ExecuteAsync("UPDATE page_index_states SET content_changed_at_utc = '2026-12-01 00:00:00'");

        await RunJobAsync(RunTime, batchSize: 3, oneBatchPerCall: true);

        Assert.Equal(oneCall, await ChecksumAsync("page_index_states"));
    }

    private async Task InsertManyItemPagesAsync(int count, short? cohortNumber, string state)
    {
        var cohort = cohortNumber is { } number
            ? await ScalarAsync(string.Create(CultureInfo.InvariantCulture, $"SELECT identifier FROM release_cohorts WHERE cohort_number = {number}")) + ""
            : "NULL";
        var game = await ScalarAsync("SELECT identifier FROM games WHERE slug = 'cs2'");
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SET SESSION cte_max_recursion_depth = 100000";
        await command.ExecuteNonQueryAsync();
#pragma warning disable CA2100 // Test-only statement built from numbers read from the database.
        command.CommandText =
            "INSERT INTO page_index_states (created_at_utc, page_type, game_identifier, entity_identifier, url_path, state, passes_data_quality, release_priority, cohort_identifier, content_changed_at_utc) "
            + "WITH RECURSIVE numbers (number) AS (SELECT 1 UNION ALL SELECT number + 1 FROM numbers WHERE number < @count) "
            + $"SELECT '2027-01-01 00:00:00', 'Item', {game}, number, CONCAT('/cs2/items/bulk-', number, '/'), @state, 1, 0, {cohort}, '2026-12-01 00:00:00' FROM numbers ORDER BY number";
#pragma warning restore CA2100
        command.Parameters.AddWithValue("@count", count);
        command.Parameters.AddWithValue("@state", state);
        await command.ExecuteNonQueryAsync();
    }

    private async Task InsertPageAsync(string pageType, string? gameSlug, short? cohortNumber, string urlPath, int? entityIdentifier = null)
    {
        var game = gameSlug is null ? "NULL" : (await ScalarAsync($"SELECT identifier FROM games WHERE slug = '{gameSlug}'")).ToString(CultureInfo.InvariantCulture);
        var cohort = cohortNumber is null ? "NULL" : (await ScalarAsync($"SELECT identifier FROM release_cohorts WHERE cohort_number = {cohortNumber}")).ToString(CultureInfo.InvariantCulture);
        var entity = entityIdentifier?.ToString(CultureInfo.InvariantCulture) ?? "NULL";
        await ExecuteAsync(
            "INSERT INTO page_index_states (created_at_utc, page_type, game_identifier, entity_identifier, url_path, state, passes_data_quality, release_priority, cohort_identifier, content_changed_at_utc) "
            + $"VALUES ('2027-01-01 00:00:00', '{pageType}', {game}, {entity}, '{urlPath}', 'Indexable', 1, 0, {cohort}, '2026-12-01 00:00:00')");
    }

    private async Task<long> DefaultVariantOfAsync(string itemSlug) =>
        await ScalarAsync($"SELECT default_variant_identifier FROM items WHERE slug = '{itemSlug}'");

    private async Task SetDailyValueAsync(long variant, string date, decimal closePrice, int marketplaceCount)
    {
        await ExecuteAsync($"DELETE FROM reference_price_daily WHERE variant_identifier = {variant} AND price_date = '{date}'");
        await ExecuteAsync(
            "INSERT INTO reference_price_daily (variant_identifier, price_date, open_price, high_price, low_price, close_price, marketplace_count, total_quantity, listed_value) "
            + string.Create(CultureInfo.InvariantCulture, $"VALUES ({variant}, '{date}', {closePrice}, {closePrice}, {closePrice}, {closePrice}, {marketplaceCount}, 10, {closePrice * 10})"));
    }

    private async Task<string?> ItemPageTimeAsync(string itemSlug) =>
        await StringAsync(
            "SELECT DATE_FORMAT(page.content_changed_at_utc, '%Y-%m-%d %H:%i:%s') FROM page_index_states AS page JOIN items AS item ON item.identifier = page.entity_identifier "
            + $"WHERE page.page_type = 'Item' AND item.slug = '{itemSlug}'");

    private async Task RunJobAsync(DateTime startedAtUtc, int? batchSize = null, bool oneBatchPerCall = false)
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(startedAtUtc));
        var overrides = new Dictionary<string, string?>();
        if (batchSize is { } size)
        {
            overrides["Sitemaps:AssignmentBatchSize"] = size.ToString(CultureInfo.InvariantCulture);
        }

        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.SitemapAssignmentJob.json"), optional: false)
            .AddInMemoryCollection(overrides)
            .Build();
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IConfiguration>(configuration);
            services.AddSitemapAssignmentJob(configuration);
        });
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().OfType<Job>().Single();

        // A deadline that has passed ends each call after its first batch, so a run with small batches spans many calls (TECH-4).
        var deadline = oneBatchPerCall ? startedAtUtc : startedAtUtc.AddSeconds(45);
        var result = await job.RunStepAsync(new JobStepContext(1, startedAtUtc, deadline, startedAtUtc, null, null), CancellationToken.None);
        for (var call = 0; !result.IsComplete && call < 10000; call++)
        {
            result = await job.RunStepAsync(new JobStepContext(1, startedAtUtc, deadline, startedAtUtc, null, result.SavedState), CancellationToken.None);
        }

        Assert.True(result.IsComplete, result.Summary);
    }

    private async Task<StoreScope> CreateStoreAsync()
    {
        var provider = fixture.CreateServiceProvider(services => services.AddSingleton<ISitemapAssignmentStore, SitemapAssignmentStore>());
        return new StoreScope(provider, provider.GetRequiredService<ISitemapAssignmentStore>());
    }

    private async Task ExecuteAsync(string statement) => await ScalarObjectAsync(statement);

    private async Task<long> ScalarAsync(string statement) =>
        Convert.ToInt64(await ScalarObjectAsync(statement), CultureInfo.InvariantCulture);

    private async Task<string?> StringAsync(string statement) =>
        Convert.ToString(await ScalarObjectAsync(statement), CultureInfo.InvariantCulture);

    private async Task<object?> ScalarObjectAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = statement;
#pragma warning restore CA2100
        return await command.ExecuteScalarAsync();
    }

    private async Task<List<string?>> StringsAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = statement;
#pragma warning restore CA2100
        var values = new List<string?>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            values.Add(reader.IsDBNull(0) ? null : reader.GetString(0));
        }

        return values;
    }

    private async Task<long> ChecksumAsync(string tableName)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Fixed table names from the tests above.
        command.CommandText = $"CHECKSUM TABLE {tableName}";
#pragma warning restore CA2100
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        return reader.GetInt64(1);
    }

    private sealed class StoreScope(ServiceProvider provider, ISitemapAssignmentStore store) : IAsyncDisposable
    {
        public ISitemapAssignmentStore Store { get; } = store;

        public ValueTask DisposeAsync() => provider.DisposeAsync();
    }
}
