using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.IndexStateEvaluationJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexStateEvaluationJob;

/// <summary>
/// <c>IndexStateEvaluationJob</c> against MySQL 8.4 with the launch schema and the sample data set anchored at 2027-01-01 12:00
/// (rule 13). Each test starts from a freshly loaded sample data set.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class IndexStateEvaluationJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime SampleNow = DatabaseFixture.SampleNowUtc;

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Running_the_job_twice_changes_no_row_the_second_time()
    {
        var clock = new FakeTimeProvider(SampleNow.AddMinutes(10));
        await RunJobAsync(clock);
        var pageChecksum = await ChecksumAsync("page_index_states");
        var eventCount = await ScalarAsync("SELECT COUNT(*) FROM cache_invalidation_events");

        clock.Advance(TimeSpan.FromMinutes(5));
        await RunJobAsync(clock);

        Assert.Equal(pageChecksum, await ChecksumAsync("page_index_states"));
        Assert.Equal(eventCount, await ScalarAsync("SELECT COUNT(*) FROM cache_invalidation_events"));
    }

    [Fact]
    public async Task Every_item_variant_container_collection_category_index_and_movers_page_gets_a_row()
    {
        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)));

        Assert.Equal(0, await ScalarAsync(
            "SELECT COUNT(*) FROM items AS item WHERE NOT EXISTS (SELECT 1 FROM containers AS container WHERE container.item_identifier = item.identifier) "
            + "AND NOT EXISTS (SELECT 1 FROM page_index_states AS page WHERE page.page_type = 'Item' AND page.entity_identifier = item.identifier)"));
        Assert.Equal(0, await ScalarAsync(
            "SELECT COUNT(*) FROM item_variants AS variant WHERE NOT EXISTS (SELECT 1 FROM containers AS container WHERE container.item_identifier = variant.item_identifier) "
            + "AND NOT EXISTS (SELECT 1 FROM page_index_states AS page WHERE page.page_type = 'Variant' AND page.entity_identifier = variant.identifier)"));
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM containers AS container WHERE NOT EXISTS (SELECT 1 FROM page_index_states AS page WHERE page.page_type = 'Container' AND page.entity_identifier = container.identifier)"));
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM collections AS collection WHERE NOT EXISTS (SELECT 1 FROM page_index_states AS page WHERE page.page_type = 'Collection' AND page.entity_identifier = collection.identifier)"));
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM item_categories AS category WHERE NOT EXISTS (SELECT 1 FROM page_index_states AS page WHERE page.page_type = 'ItemList' AND page.entity_identifier = category.identifier)"));
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM indexes AS market_index WHERE NOT EXISTS (SELECT 1 FROM page_index_states AS page WHERE page.page_type = 'Index' AND page.entity_identifier = market_index.identifier)"));
        Assert.Equal(1, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE url_path = '/cs2/movers/gainers/' AND page_type = 'Movers'"));
        Assert.Equal(1, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE url_path = '/cs2/movers/losers/' AND page_type = 'Movers'"));
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE url_path LIKE '/pokemon/movers/%'"));
        Assert.Equal(1, await ScalarAsync(
            "SELECT COUNT(*) FROM page_index_states AS page JOIN item_variants AS variant ON variant.identifier = page.entity_identifier "
            + "JOIN items AS item ON item.identifier = variant.item_identifier "
            + "WHERE page.page_type = 'Variant' AND item.slug = 'ak-47-redline' AND variant.slug = 'field-tested' AND page.url_path = '/cs2/items/ak-47-redline/field-tested/'"));
    }

    [Fact]
    public async Task An_index_page_opens_before_the_first_value_and_a_retired_index_has_none()
    {
        await ExecuteAsync(
            "INSERT INTO indexes (game_identifier, slug, configuration_key, name, base_value, base_date, divisor, status, created_at_utc) VALUES "
            + "(NULL, 'test-new-index', 'test-new-index', 'Test new index', 1000, '2027-01-01', 1, 'Draft', '2027-01-01 00:00:00'), "
            + "(NULL, 'test-old-index', 'test-old-index', 'Test old index', 1000, '2027-01-01', 1, 'Retired', '2027-01-01 00:00:00')");

        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)));

        Assert.Equal("NoIndex", await StringAsync(StateOf("/indexes/test-new-index/")));
        Assert.Equal("Hidden", await StringAsync(StateOf("/indexes/test-old-index/")));
    }

    [Fact]
    public async Task A_new_item_without_data_gets_a_hidden_row_and_an_existing_row_keeps_its_path()
    {
        var existingPath = await StringAsync("SELECT url_path FROM page_index_states WHERE page_type = 'Item' AND entity_identifier = (SELECT identifier FROM items WHERE slug = 'ak-47-redline')");
        await ExecuteAsync("UPDATE items SET slug = 'ak-47-redline-renamed' WHERE slug = 'ak-47-redline'");
        await ExecuteAsync(
            "INSERT INTO items (identifier, game_identifier, item_class_identifier, category_identifier, rarity_identifier, source_key, name, slug, status, updated_at_utc, created_at_utc) "
            + "SELECT 990001, game_identifier, item_class_identifier, category_identifier, rarity_identifier, 'test-new-item', 'Test new item', 'test-new-item', 'Active', '2027-01-01 00:00:00', '2027-01-01 00:00:00' "
            + "FROM items WHERE slug = 'ak-47-redline-renamed'");

        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)));

        Assert.Equal("Hidden", await StringAsync("SELECT state FROM page_index_states WHERE page_type = 'Item' AND entity_identifier = 990001"));
        Assert.Equal("/cs2/items/test-new-item/", await StringAsync("SELECT url_path FROM page_index_states WHERE page_type = 'Item' AND entity_identifier = 990001"));
        Assert.Equal(existingPath, await StringAsync("SELECT url_path FROM page_index_states WHERE page_type = 'Item' AND entity_identifier = (SELECT identifier FROM items WHERE slug = 'ak-47-redline-renamed')"));
    }

    [Fact]
    public async Task The_sample_entities_pass_fail_and_hide_as_the_task_states()
    {
        // The sample catalogue has no images; the item rule needs one (product specification section 3.4).
        await ExecuteAsync("UPDATE items SET image_source_url = 'https://example.invalid/ak-47-redline.png' WHERE slug = 'ak-47-redline'");

        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)));

        Assert.Null(await ScalarObjectAsync(ItemPage("ak-47-redline", "data_quality_reason")) as string);
        Assert.Equal(1, await ScalarAsync(ItemPage("ak-47-redline", "passes_data_quality")));
        Assert.Equal(0, await ScalarAsync(ItemPage("sticker-crown-foil", "passes_data_quality")));
        Assert.False(string.IsNullOrEmpty(await StringAsync(ItemPage("sticker-crown-foil", "data_quality_reason"))));
        Assert.Equal("Hidden", await StringAsync(ItemPage("charm-lil-ava", "state")));
    }

    [Fact]
    public async Task A_container_without_odds_needs_prices_for_its_contents_and_no_valuation()
    {
        const string reason = "SELECT COALESCE(page.data_quality_reason, '') FROM page_index_states AS page WHERE page.page_type = 'Container' AND page.entity_identifier = (SELECT MIN(container_identifier) FROM container_contents)";
        const string container = "(SELECT identifier FROM (SELECT MIN(container_identifier) AS identifier FROM container_contents) AS first_container)";
        await ExecuteAsync($"DELETE FROM container_rarity_odds WHERE container_identifier = {container}");
        await ExecuteAsync($"DELETE FROM container_valuation_daily WHERE container_identifier = {container}");
        await ExecuteAsync(
            "INSERT INTO reference_prices (variant_identifier, price, marketplace_count, total_quantity, listed_value, price_changed_at_utc, calculated_at_utc) "
            + $"SELECT variant.identifier, 1, 3, 9, 9, '2027-01-01 00:00:00', '2027-01-01 00:00:00' FROM item_variants AS variant JOIN container_contents AS content ON content.item_identifier = variant.item_identifier WHERE content.container_identifier = {container} "
            + "ON DUPLICATE KEY UPDATE price = 1");

        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)));
        var priced = await StringAsync(reason);

        await ExecuteAsync($"UPDATE reference_prices SET price = NULL WHERE variant_identifier IN (SELECT variant.identifier FROM item_variants AS variant JOIN container_contents AS content ON content.item_identifier = variant.item_identifier WHERE content.container_identifier = {container})");
        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(20)));

        Assert.DoesNotContain("valuation", priced, StringComparison.Ordinal);
        Assert.DoesNotContain("percent of contents priced", priced, StringComparison.Ordinal);
        Assert.Contains("0 of 90 percent of contents priced", await StringAsync(reason), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Pages_with_data_are_served_and_no_released_page_is_hidden()
    {
        await ExecuteAsync("DELETE FROM page_index_states WHERE page_type IN ('Item', 'Variant') AND cohort_identifier IS NULL");

        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)));

        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE cohort_identifier IS NOT NULL AND state = 'Hidden'"));
        Assert.Equal("NoIndex", await StringAsync(ItemPage("sticker-crown-foil", "state")));
        Assert.Equal(0, await ScalarAsync(
            "SELECT COUNT(*) FROM page_index_states AS page JOIN items AS item ON item.identifier = page.entity_identifier "
            + "WHERE page.page_type = 'Item' AND page.state = 'Hidden' AND EXISTS (SELECT 1 FROM item_variants AS variant "
            + "JOIN reference_price_daily AS daily ON daily.variant_identifier = variant.identifier WHERE variant.item_identifier = item.identifier)"));
    }

    [Fact]
    public async Task A_paused_gate_never_makes_a_page_indexable_that_was_not()
    {
        await ExecuteAsync("UPDATE page_index_states SET state = 'NoIndex' WHERE state = 'Indexable' AND page_type = 'Item'");

        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)), paused: true);

        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE state = 'Indexable' AND page_type = 'Item'"));
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(3, 0)]
    public async Task Thirty_days_of_history_allow_two_gaps_and_fail_with_three(int gapDays, long expectedPasses)
    {
        await ExecuteAsync("UPDATE items SET image_source_url = 'https://example.invalid/ak-47-redline.png' WHERE slug = 'ak-47-redline'");
        var variant = await ScalarAsync("SELECT default_variant_identifier FROM items WHERE slug = 'ak-47-redline'");
        // The window of 32 complete days ends yesterday (2026-12-31); keep exactly 32 closes in it and remove the first gapDays.
        await ExecuteAsync($"DELETE FROM reference_price_daily WHERE variant_identifier = {variant} AND price_date BETWEEN '2026-11-30' AND '2026-12-31' AND price_date < DATE_ADD('2026-11-30', INTERVAL {gapDays} DAY)");

        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)));

        Assert.Equal(32 - gapDays, await ScalarAsync($"SELECT COUNT(*) FROM reference_price_daily WHERE variant_identifier = {variant} AND price_date BETWEEN '2026-11-30' AND '2026-12-31'"));
        Assert.Equal(expectedPasses, await ScalarAsync(ItemPage("ak-47-redline", "passes_data_quality")));
    }

    [Theory]
    [InlineData(30, 5, "2027-01-01", false, 1)]
    [InlineData(7, 5, "2027-01-01", false, 0)]
    [InlineData(30, 0, "2027-01-01", false, 0)]
    [InlineData(30, 5, "2026-10-01", false, 0)]
    [InlineData(30, 5, "2027-01-01", true, 1)]
    public async Task A_source_with_sales_over_thirty_days_counts_as_thirty_days_of_history(int windowDays, int volume, string observedOn, bool hasSeries, long expectedPasses)
    {
        await ExecuteAsync("UPDATE items SET image_source_url = 'https://example.invalid/ak-47-redline.png' WHERE slug = 'ak-47-redline'");
        var variant = await ScalarAsync("SELECT default_variant_identifier FROM items WHERE slug = 'ak-47-redline'");
        await ExecuteAsync($"DELETE FROM reference_price_daily WHERE variant_identifier = {variant}");
        await ExecuteAsync($"DELETE FROM source_price_daily WHERE variant_identifier = {variant}");
        await ExecuteAsync($"DELETE FROM source_sales_statistics WHERE variant_identifier = {variant}");
        await ExecuteAsync(
            "INSERT INTO source_sales_statistics (variant_identifier, source_name, window_days, volume, currency_code, observed_at_utc) "
            + $"VALUES ({variant}, 'Skinport', {windowDays}, {volume}, 'USD', '{observedOn} 11:00:00')");
        if (hasSeries)
        {
            await ExecuteAsync(
                "INSERT INTO source_price_daily (variant_identifier, source_name, price_date, price_kind, price_amount, currency_code, imported_at_utc) "
                + $"VALUES ({variant}, 'CsFloatHistory', '2026-12-30', 'AverageSale', 4.50, 'USD', '2027-01-01 11:00:00')");
        }

        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)));

        Assert.Equal(expectedPasses, await ScalarAsync(ItemPage("ak-47-redline", "passes_data_quality")));
    }

    [Fact]
    public async Task Sales_over_thirty_days_no_longer_count_once_a_backcast_shows_a_shorter_history()
    {
        await ExecuteAsync("UPDATE items SET image_source_url = 'https://example.invalid/ak-47-redline.png' WHERE slug = 'ak-47-redline'");
        var variant = await ScalarAsync("SELECT default_variant_identifier FROM items WHERE slug = 'ak-47-redline'");
        await ExecuteAsync($"DELETE FROM reference_price_daily WHERE variant_identifier = {variant} AND price_date < '2026-12-25'");
        await ExecuteAsync($"DELETE FROM source_sales_statistics WHERE variant_identifier = {variant}");
        await ExecuteAsync(
            "INSERT INTO source_sales_statistics (variant_identifier, source_name, window_days, volume, currency_code, observed_at_utc) "
            + $"VALUES ({variant}, 'Skinport', 30, 5, 'USD', '2027-01-01 11:00:00')");
        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)));
        Assert.Equal(1, await ScalarAsync(ItemPage("ak-47-redline", "passes_data_quality")));

        await ExecuteAsync($"UPDATE reference_price_daily SET history_basis = 'Backcast' WHERE variant_identifier = {variant} AND price_date = '2026-12-25'");
        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(20)));

        Assert.Equal(0, await ScalarAsync(ItemPage("ak-47-redline", "passes_data_quality")));
    }

    [Fact]
    public async Task An_item_with_only_a_marketplace_price_is_served_not_hidden()
    {
        var variant = await ScalarAsync("SELECT default_variant_identifier FROM items WHERE slug = 'charm-lil-ava'");
        var marketplace = await ScalarAsync("SELECT MIN(identifier) FROM marketplaces");
        await ExecuteAsync(
            "INSERT INTO marketplace_listing_summaries (variant_identifier, marketplace_identifier, lowest_price, quantity, last_changed_at_utc, last_seen_at_utc) "
            + $"VALUES ({variant}, {marketplace}, 4.50, 3, '2027-01-01 11:00:00', '2027-01-01 11:55:00')");

        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)));

        Assert.Equal("NoIndex", await StringAsync(ItemPage("charm-lil-ava", "state")));
    }

    [Fact]
    public async Task Small_batches_over_several_calls_give_the_same_rows_as_one_call()
    {
        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)));
        var oneCall = await ChecksumAsync("page_index_states");
        await fixture.ResetAsync();

        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)), batchSize: 3);

        Assert.Equal(oneCall, await ChecksumAsync("page_index_states"));
    }

    [Fact]
    public async Task Marketplaces_and_their_comparisons_get_rows_and_are_indexed_together()
    {
        await ExecuteAsync("DELETE FROM page_index_states WHERE page_type IN ('Marketplace', 'MarketplaceComparison')");
        var settings = new Dictionary<string, string?>
        {
            ["IndexationGate:Rules:Marketplace:MinimumPricedItems"] = "1",
            ["IndexationGate:Rules:MarketplaceComparison:MinimumSharedItems"] = "1",
            ["IndexationGate:Rules:MarketplaceComparison:Marketplaces:0"] = "skinport",
            ["IndexationGate:Rules:MarketplaceComparison:Marketplaces:1"] = "waxpeer",
        };
        foreach (var connectorName in new[] { "Skinport", "Waxpeer" })
        {
            settings[$"Marketplaces:{connectorName}:Fees:VerifiedOnDate"] = "2026-12-22";
            settings[$"Marketplaces:{connectorName}:Fees:SourceUrl"] = "https://example.invalid/fees";
        }

        await ExecuteAsync(
            "INSERT INTO content_pages (created_at_utc, content_type, source_path, url_path, title, description, related_entity_type, related_entity_identifier, published_on, updated_on, is_draft, content_hash) "
            + "SELECT '2027-01-01 00:00:00', 'MarketplaceProfile', CONCAT('test/', slug), CONCAT('/test/', slug, '/'), name, name, 'Marketplace', identifier, '2027-01-01', '2027-01-01', 0, REPEAT('0', 64) "
            + "FROM marketplaces WHERE slug IN ('skinport', 'waxpeer')");

        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)), settings: settings);

        // Without a cohort a page is served and stays out of search engines.
        Assert.Equal("NoIndex", await StringAsync(StateOf("/marketplaces/skinport/")));
        Assert.Equal("NoIndex", await StringAsync(StateOf("/marketplaces/skinport-vs-waxpeer/")));
        Assert.Equal(1, await ScalarAsync("SELECT passes_data_quality FROM page_index_states WHERE url_path = '/marketplaces/skinport-vs-waxpeer/'"));

        await ExecuteAsync("UPDATE page_index_states SET cohort_identifier = (SELECT MIN(identifier) FROM release_cohorts WHERE status <> 'Planned') WHERE url_path IN ('/marketplaces/skinport-vs-waxpeer/', '/marketplaces/skinport/')");
        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(20)), settings: settings);
        Assert.Equal("Indexable", await StringAsync(StateOf("/marketplaces/skinport/")));
        Assert.Equal("NoIndex", await StringAsync(StateOf("/marketplaces/skinport-vs-waxpeer/")));

        await ExecuteAsync("UPDATE page_index_states SET cohort_identifier = (SELECT MIN(identifier) FROM release_cohorts WHERE status <> 'Planned') WHERE url_path = '/marketplaces/waxpeer/'");
        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(30)), settings: settings);
        Assert.Equal("Indexable", await StringAsync(StateOf("/marketplaces/skinport-vs-waxpeer/")));

        // A marketplace that is no longer displayed answers 404, so its pages leave the sitemap without the days of grace.
        await ExecuteAsync("UPDATE marketplaces SET is_displayed = 0 WHERE slug = 'waxpeer'");
        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(40)), settings: settings);
        Assert.Equal("NoIndex", await StringAsync(StateOf("/marketplaces/waxpeer/")));
        Assert.Equal("NoIndex", await StringAsync(StateOf("/marketplaces/skinport-vs-waxpeer/")));
        Assert.Equal("Indexable", await StringAsync(StateOf("/marketplaces/skinport/")));
    }

    [Fact]
    public async Task A_comparison_without_a_shared_item_is_hidden()
    {
        await ExecuteAsync("DELETE FROM page_index_states WHERE page_type = 'MarketplaceComparison'");
        await ExecuteAsync("DELETE FROM marketplace_listing_summaries WHERE marketplace_identifier = (SELECT identifier FROM marketplaces WHERE slug = 'waxpeer')");

        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)));

        Assert.Equal("Hidden", await StringAsync(StateOf("/marketplaces/skinport-vs-waxpeer/")));
        Assert.NotEqual("Hidden", await StringAsync(StateOf("/marketplaces/waxpeer/")));
    }

    private static string StateOf(string path) => $"SELECT state FROM page_index_states WHERE url_path = '{path}'";

    private static string ItemPage(string itemSlug, string column) =>
        $"SELECT page.{column} FROM page_index_states AS page JOIN items AS item ON item.identifier = page.entity_identifier WHERE page.page_type = 'Item' AND item.slug = '{itemSlug}'";

    private async Task RunJobAsync(FakeTimeProvider clock, bool paused = false, int batchSize = 1000, Dictionary<string, string?>? settings = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["IndexationGate:Paused"] = paused ? "true" : "false",
                ["IndexationGate:WriteBatchSize"] = batchSize.ToString(CultureInfo.InvariantCulture),
            })
            .AddInMemoryCollection(settings ?? [])
            .Build();
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IConfiguration>(configuration);
            services.AddIndexStateEvaluationJob(configuration);
        });
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().OfType<Job>().Single();
        var now = clock.GetUtcNow().UtcDateTime;

        // Each call has no budget left after its first batch, so a run with small batches spans many calls (TECH-4).
        var deadline = batchSize < 1000 ? now : now.AddSeconds(45);
        var result = await job.RunStepAsync(new JobStepContext(1, now, deadline, now, null, null), CancellationToken.None);
        for (var call = 0; !result.IsComplete && call < 10000; call++)
        {
            result = await job.RunStepAsync(new JobStepContext(1, now, deadline, now, null, result.SavedState), CancellationToken.None);
        }

        Assert.True(result.IsComplete, result.Summary);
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
}
