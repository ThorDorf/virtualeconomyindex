using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJobCohortRelease;
using VirtualEconomyIndex.Worker.Tests.Jobs.SingleSourceGameEligibility;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexStateEvaluationJobCohortRelease;

/// <summary>
/// ING-050 against MySQL 8.4. Each test starts without page rows and with five planned cohorts; the fixture keeps
/// <c>release_cohorts</c> on a reset, so this class puts back what it found.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CohortReleaseStepIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime Now = DatabaseFixture.SampleNowUtc;

    private List<string> cohortRestoreStatements = [];

    private int nextIdentifier = 1;

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        cohortRestoreStatements = await ColumnAsync(
            "SELECT CONCAT('UPDATE release_cohorts SET status = ', QUOTE(status), ', opened_at_utc = ', QUOTE(opened_at_utc), ', page_count = ', page_count, ', size_limit = ', size_limit, ' WHERE identifier = ', identifier) FROM release_cohorts");
        await ExecuteAsync("DELETE FROM internal_links");
        await ExecuteAsync("DELETE FROM page_index_states");
        await ExecuteAsync("DELETE FROM indexation_checks");
        await ExecuteAsync("DELETE FROM game_update_entities");
        await ExecuteAsync("DELETE FROM game_updates");
        await ExecuteAsync("UPDATE reference_prices SET marketplace_count = 3");
        await ExecuteAsync("UPDATE release_cohorts SET status = 'Planned', opened_at_utc = NULL, page_count = 0");
    }

    public async Task DisposeAsync()
    {
        await ExecuteAsync("DELETE FROM page_index_states");
        foreach (var statement in cohortRestoreStatements)
        {
            await ExecuteAsync(statement);
        }

        await fixture.ResetAsync();
    }

    [Fact]
    public async Task WithoutOpenFirstCohortNothingIsOpenedOrReleased()
    {
        await InsertPagesAsync("Item", 3);
        await InsertUpdateAsync(1, Now.AddDays(-1), 3);

        await RunAsync(("OpenFirstCohort", "false"));

        Assert.Equal(["1 Planned 0", "2 Planned 0"], await CohortsAsync(2));
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE cohort_identifier IS NOT NULL OR released_at_utc IS NOT NULL"));
    }

    [Fact]
    public async Task ThePagesOfTheHighestPriorityFillTheFirstCohortUpToItsSize()
    {
        await ExecuteAsync("UPDATE release_cohorts SET size_limit = 5");
        await ExecuteAsync("UPDATE release_cohorts SET status = IF(cohort_number = 1, 'Open', 'Closed'), opened_at_utc = '2026-12-01'");
        await InsertPagesAsync("Item", 8, priority: identifier => identifier <= 4 ? 10 : 20);

        await RunAsync(("CohortFillBatchSize", "2"));

        Assert.Equal(["1 Open 5"], await CohortsAsync(1));
        Assert.Equal(["1", "5", "6", "7", "8"], await ReleasedAsync(1));
        Assert.Equal(5, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE released_at_utc = '2027-01-01 12:00:00'"));
    }

    [Fact]
    public async Task AFullCohortIsClosedAndTheNextOneFilledInTheSameRun()
    {
        await ExecuteAsync("UPDATE release_cohorts SET size_limit = 3");
        await InsertPagesAsync("Item", 7);

        await RunAsync();

        Assert.Equal(["1 Closed 3", "2 Closed 3", "3 Open 1", "4 Planned 0", "5 Planned 0"], await CohortsAsync(5));
        Assert.Equal(["4", "5", "6"], await ReleasedAsync(2));

        var checksums = await ChecksumsAsync();
        await RunAsync();
        Assert.Equal(checksums, await ChecksumsAsync());
    }

    /// <summary>A page of an unreleased game answers 404.</summary>
    [Fact]
    public async Task APageOfAnUnreleasedGameIsNeverReleased()
    {
        await SecondGame.AddAsync(fixture);
        try
        {
            await InsertPagesAsync("Item", 1, priority: _ => 100, extra: "game_identifier = 900");
            await InsertPagesAsync("Item", 1);

            await RunAsync();

            Assert.Equal(["2"], await ReleasedAsync(1));
        }
        finally
        {
            await ExecuteAsync("DELETE FROM page_index_states");
            await SecondGame.RemoveAsync(fixture);
        }
    }

    [Fact]
    public async Task TheQuotasOfCohortOneHoldAndDoNotApplyToCohortTwo()
    {
        await ExecuteAsync("UPDATE release_cohorts SET size_limit = 100 WHERE cohort_number = 1");
        await InsertPagesAsync("Container", 45, priority: _ => 30);
        await InsertPagesAsync("Collection", 25, priority: _ => 30);
        await InsertPagesAsync("Marketplace", 10, priority: _ => 30);
        await InsertPagesAsync("Item", 40, priority: _ => 10);

        await RunAsync(("CohortFillBatchSize", "30"));

        Assert.Equal(["Collection 20", "Container 40", "Item 32", "Marketplace 8"], await TypesAsync(1));
        Assert.Equal(["Collection 5", "Container 5", "Item 8", "Marketplace 2"], await TypesAsync(2));
    }

    [Fact]
    public async Task TheFirstCohortTakesPagesThatNoCrawlHasCountedYetButNoneWithoutAPriority()
    {
        await InsertPagesAsync("Item", 1, extra: "inbound_link_count = 4");
        await InsertPagesAsync("Item", 1, extra: "inbound_link_count = NULL");
        await InsertPagesAsync("Item", 1, priority: _ => 0);

        await RunAsync();

        Assert.Equal(["1", "2"], await ReleasedAsync(1));
    }

    [Fact]
    public async Task APageWaitsWhileItsPriceRestsOnTooFewMarketplaces()
    {
        await InsertPagesAsync("Item", 2);
        await ExecuteAsync("UPDATE reference_prices SET marketplace_count = 2 WHERE variant_identifier = (SELECT default_variant_identifier FROM items WHERE identifier = 1)");

        await RunAsync();

        Assert.Equal(["2"], await ReleasedAsync(1));
    }

    [Fact]
    public async Task APageWaitsWithTooFewLinksAFailedCheckAPruneOrAnUngatedType()
    {
        await ExecuteAsync("UPDATE release_cohorts SET status = 'Closed', opened_at_utc = '2026-12-01' WHERE cohort_number = 1");
        await ExecuteAsync("UPDATE release_cohorts SET status = 'Open', opened_at_utc = '2026-12-01' WHERE cohort_number = 2");
        await InsertPagesAsync("Item", 1, extra: "inbound_link_count = 4");
        await InsertPagesAsync("Item", 1, extra: "inbound_link_count = NULL");
        await InsertPagesAsync("Item", 1, extra: "passes_data_quality = 0");
        await InsertPagesAsync("Item", 1, extra: "pruned_at_utc = '2026-12-31'");
        await InsertPagesAsync("Content", 1);
        await InsertPagesAsync("Static", 1);
        await InsertPagesAsync("Item", 1);

        await RunAsync(("FirstInboundLinkCohort", "2"));

        Assert.Equal(["7"], await ReleasedAsync(2));
    }

    [Fact]
    public async Task WithTheShippedSettingsNoCohortWaitsForTheLinkCrawl()
    {
        await ExecuteAsync("UPDATE release_cohorts SET status = 'Closed', opened_at_utc = '2026-12-01' WHERE cohort_number = 1");
        await ExecuteAsync("UPDATE release_cohorts SET status = 'Open', opened_at_utc = '2026-12-01' WHERE cohort_number = 2");
        await InsertPagesAsync("Item", 1, extra: "inbound_link_count = 4");
        await InsertPagesAsync("Item", 1, extra: "inbound_link_count = NULL");

        await RunAsync();

        Assert.Equal(["1", "2"], await ReleasedAsync(2));
    }

    [Fact]
    public async Task ACohortOutsideTheSequenceIsNeverOpened()
    {
        await ExecuteAsync("UPDATE release_cohorts SET size_limit = 1");
        await ExecuteAsync("UPDATE release_cohorts SET cohort_number = 80 WHERE cohort_number = 3");
        try
        {
            await InsertPagesAsync("Item", 5);

            await RunAsync();

            Assert.Equal(["1 Closed 1", "2 Open 1", "4 Planned 0", "5 Planned 0", "80 Planned 0"], await CohortsAsync(5));
        }
        finally
        {
            await ExecuteAsync("UPDATE release_cohorts SET cohort_number = 3 WHERE cohort_number = 80");
        }
    }

    [Fact]
    public async Task ThePilotCohortOfOneGameNeitherTakesPagesNorCountsAsTheOpenOne()
    {
        await ExecuteAsync("UPDATE release_cohorts SET status = 'Open' WHERE cohort_number = 90");
        await InsertPagesAsync("Item", 5);

        await RunAsync();

        Assert.Equal(["1 Open 5", "90 Open 0"], (await CohortsAsync(6)).Where(cohort => cohort.Contains("Open", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task AVariantWaitsForCohortFourAndThenNeedsAKnifeAGloveOrAHighMedianPrice()
    {
        var knife = await ScalarAsync(VariantOfClass("= 'Knife'"));
        var expensive = await ScalarAsync(VariantOfClass("NOT IN ('Knife', 'Gloves')"));
        var cheap = await ScalarAsync(VariantOfClass("NOT IN ('Knife', 'Gloves')") + " OFFSET 1");
        await ExecuteAsync("DELETE FROM reference_price_daily");
        for (var day = 1; day <= 3; day++)
        {
            // The median of the expensive one is 501; the mean of the cheap one is above 500, its median is not.
            await InsertCloseAsync(expensive, day, day == 1 ? 1m : 501m);
            await InsertCloseAsync(cheap, day, day == 1 ? 9000m : 500m);
        }

        await InsertPagesAsync("Variant", 1, extra: $"entity_identifier = {knife}");
        await InsertPagesAsync("Variant", 1, extra: $"entity_identifier = {expensive}");
        await InsertPagesAsync("Variant", 1, extra: $"entity_identifier = {cheap}");

        await ExecuteAsync("UPDATE release_cohorts SET status = 'Closed', opened_at_utc = '2026-12-01' WHERE cohort_number < 3");
        await ExecuteAsync("UPDATE release_cohorts SET status = 'Open', opened_at_utc = '2026-12-01' WHERE cohort_number = 3");
        await RunAsync();
        Assert.Empty(await ReleasedAsync(3));

        await ExecuteAsync("UPDATE release_cohorts SET status = 'Closed' WHERE cohort_number = 3");
        await ExecuteAsync("UPDATE release_cohorts SET status = 'Open', opened_at_utc = '2026-12-01' WHERE cohort_number = 4");
        await RunAsync();
        Assert.Equal(["1", "2"], await ReleasedAsync(4));
    }

    [Fact]
    public async Task ReleaseDayPagesStopAtTheMaximumAndDoNotCount()
    {
        await InsertPagesAsync("Item", 70, priority: identifier => identifier, extra: "passes_data_quality = 0, inbound_link_count = NULL");
        await InsertPagesAsync("Update", 1, priority: _ => 1000, extra: "entity_identifier = 1");
        await InsertUpdateAsync(1, Now.AddDays(-29), 70);
        await InsertUpdateAsync(2, Now.AddDays(-31), 10);

        await RunAsync();
        await RunAsync();

        Assert.Equal(["1 Open 0"], await CohortsAsync(1));
        Assert.Equal(60, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE game_update_identifier = 1 AND cohort_identifier IS NOT NULL AND released_at_utc IS NOT NULL"));
        Assert.Equal(60, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE cohort_identifier IS NOT NULL"));

        // The update page and the 59 items of the highest priority (12 to 70).
        Assert.Equal(12, await ScalarAsync("SELECT MIN(identifier) FROM page_index_states WHERE cohort_identifier IS NOT NULL"));
        Assert.Equal(1, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE page_type = 'Update' AND cohort_identifier IS NOT NULL"));
    }

    [Theory]
    [InlineData("OpenNextCohort", "2026-12-28", true)]
    [InlineData("OpenNextCohort", "2026-12-14", false)]
    [InlineData("Hold", "2026-12-28", false)]
    public async Task WithTheThresholdTheNextCohortNeedsANewerCheckThatOpensIt(string decision, string checkDate, bool opens)
    {
        await ExecuteAsync("UPDATE release_cohorts SET status = 'Open', opened_at_utc = '2026-12-20 05:00:00', page_count = size_limit WHERE cohort_number = 1");
        await InsertCheckAsync("2026-12-07", "OpenNextCohort");
        await InsertCheckAsync(checkDate, decision);

        await RunAsync(("Cohorts:RequireIndexationThreshold", "true"));

        Assert.Equal(opens ? ["1 Closed 300", "2 Open 0"] : ["1 Open 300", "2 Planned 0"], await CohortsAsync(2));
    }

    [Fact]
    public async Task APausedGateChangesNothing()
    {
        await InsertPagesAsync("Item", 3);
        await InsertUpdateAsync(1, Now.AddDays(-1), 3);
        var checksums = await ChecksumsAsync();

        await RunAsync(("Paused", "true"));

        Assert.Equal(checksums, await ChecksumsAsync());
    }

    [Fact]
    public async Task APageKeepsTheCohortItHas()
    {
        await ExecuteAsync("UPDATE release_cohorts SET status = 'Closed', opened_at_utc = '2026-12-01' WHERE cohort_number = 1");
        await ExecuteAsync("UPDATE release_cohorts SET status = 'Open', opened_at_utc = '2026-12-02' WHERE cohort_number = 2");
        await InsertPagesAsync("Item", 2, extra: "cohort_identifier = (SELECT identifier FROM release_cohorts WHERE cohort_number = 1), released_at_utc = '2026-12-01'");
        await InsertPagesAsync("Item", 1);
        await InsertUpdateAsync(1, Now.AddDays(-1), 2);

        await RunAsync();

        Assert.Equal(["1", "2"], await ReleasedAsync(1));
        Assert.Equal(["3"], await ReleasedAsync(2));
        Assert.Equal(2, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE released_at_utc = '2026-12-01' AND game_update_identifier IS NULL"));
    }

    private static string VariantOfClass(string condition) =>
        "SELECT variant.identifier FROM item_variants AS variant JOIN items AS item ON item.identifier = variant.item_identifier "
        + $"JOIN item_classes AS item_class ON item_class.identifier = item.item_class_identifier WHERE item_class.class_key {condition} ORDER BY variant.identifier LIMIT 1";

    private async Task RunAsync(params (string Key, string Value)[] settings)
    {
        var overrides = new Dictionary<string, string?> { ["IndexationGate:OpenFirstCohort"] = "true" };
        foreach (var (key, value) in settings)
        {
            overrides["IndexationGate:" + key] = value;
        }

        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddConfiguration(CohortReleaseStepTests.LoadFragment())
            .AddInMemoryCollection(overrides)
            .Build();
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddIndexStateEvaluationJob(configuration);
            services.AddCohortRelease(configuration);
        });
        await using var scope = provider.CreateAsyncScope();
        var step = scope.ServiceProvider.GetServices<IIndexStateEvaluationStep>().OfType<CohortReleaseStep>().Single();
        Assert.Equal(300, step.Order);

        string? position = null;
        var batches = 0;
        do
        {
            position = (await step.ExecuteBatchAsync(Now, position, CancellationToken.None)).NextPosition;
            batches++;
            Assert.True(batches < 100, "The step does not end.");
        }
        while (position is not null);
    }

    /// <summary>Inserts pages that qualify; the entity of a page is its identifier. <paramref name="extra"/> changes them afterwards.</summary>
    private async Task InsertPagesAsync(string pageType, int count, Func<int, int>? priority = null, string? extra = null)
    {
        var first = nextIdentifier;
        nextIdentifier += count;
        var values = string.Join(", ", Enumerable.Range(first, count).Select(identifier => string.Create(
            CultureInfo.InvariantCulture,
            $"({identifier}, '2026-12-01', '{pageType}', {identifier}, '/page-{identifier}/', 'NoIndex', 1, {priority?.Invoke(identifier) ?? 10}, '2026-12-01', 5)")));
        await ExecuteAsync("INSERT INTO page_index_states (identifier, created_at_utc, page_type, entity_identifier, url_path, state, passes_data_quality, release_priority, content_changed_at_utc, inbound_link_count) VALUES " + values);
        if (extra is not null)
        {
            await ExecuteAsync($"UPDATE page_index_states SET {extra} WHERE identifier >= {first}");
        }
    }

    /// <summary>A game update whose entities are the items 1 to <paramref name="itemCount"/>.</summary>
    private async Task InsertUpdateAsync(int identifier, DateTime publishedAtUtc, int itemCount)
    {
        var published = publishedAtUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        await ExecuteAsync(
            "INSERT INTO game_updates (identifier, created_at_utc, game_identifier, update_type, source_name, source_key, title, slug, published_at_utc, detected_at_utc, status) "
            + $"SELECT {identifier}, '{published}', MIN(identifier), 'ContainerRelease', 'Manual', 'test-{identifier}', 'Test', 'test-{identifier}', '{published}', '{published}', 'Published' FROM games");
        await ExecuteAsync(
            "INSERT INTO game_update_entities (game_update_identifier, entity_type, entity_identifier) VALUES "
            + string.Join(", ", Enumerable.Range(1, itemCount).Select(item => $"({identifier}, 'Item', {item})")));
    }

    private Task InsertCloseAsync(long variantIdentifier, int daysAgo, decimal price) =>
        ExecuteAsync(string.Create(
            CultureInfo.InvariantCulture,
            $"INSERT INTO reference_price_daily (variant_identifier, price_date, close_price, marketplace_count, total_quantity, listed_value) VALUES ({variantIdentifier}, DATE_SUB('2027-01-01', INTERVAL {daysAgo} DAY), {price}, 3, 1, 0)"));

    private Task InsertCheckAsync(string checkDate, string decision) =>
        ExecuteAsync(
            "INSERT INTO indexation_checks (created_at_utc, cohort_identifier, check_date, source_name, submitted_page_count, indexed_page_count, crawled_not_indexed_page_count, "
            + "discovered_not_indexed_page_count, indexed_share, crawled_not_indexed_share, cohort_age_days, passes_all_checks, decision) "
            + $"SELECT '2026-12-28', identifier, '{checkDate}', 'ManualEntry', 300, 240, 10, 10, 0.8, 0.03, 20, 1, '{decision}' FROM release_cohorts WHERE cohort_number = 1");

    private async Task<List<string>> CohortsAsync(int count) =>
        await ColumnAsync($"SELECT CONCAT(cohort_number, ' ', status, ' ', page_count) FROM release_cohorts ORDER BY cohort_number LIMIT {count}");

    private async Task<List<string>> ReleasedAsync(int cohortNumber) =>
        await ColumnAsync($"SELECT CAST(page.identifier AS CHAR) FROM page_index_states AS page JOIN release_cohorts AS cohort ON cohort.identifier = page.cohort_identifier WHERE cohort.cohort_number = {cohortNumber} ORDER BY page.identifier");

    private async Task<List<string>> TypesAsync(int cohortNumber) =>
        await ColumnAsync($"SELECT CONCAT(page.page_type, ' ', COUNT(*)) FROM page_index_states AS page JOIN release_cohorts AS cohort ON cohort.identifier = page.cohort_identifier WHERE cohort.cohort_number = {cohortNumber} GROUP BY page.page_type ORDER BY page.page_type");

    private async Task<string> ChecksumsAsync() =>
        string.Join(' ', (await RowsAsync("CHECKSUM TABLE page_index_states, release_cohorts", reader => reader.GetInt64(1))));

    private Task<List<string>> ColumnAsync(string statement) => RowsAsync(statement, reader => reader.GetString(0));

    private async Task<long> ScalarAsync(string statement) =>
        (await RowsAsync(statement, reader => Convert.ToInt64(reader.GetValue(0), CultureInfo.InvariantCulture))).Single();

    private async Task ExecuteAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = statement;
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }

    private async Task<List<T>> RowsAsync<T>(string statement, Func<MySqlConnector.MySqlDataReader, T> read)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = statement;
#pragma warning restore CA2100
        var rows = new List<T>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            rows.Add(read(reader));
        }

        return rows;
    }
}
