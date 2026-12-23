using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob;
using VirtualEconomyIndex.Worker.Jobs.SingleSourceGameEligibility;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.SingleSourceGameEligibility;

/// <summary>
/// EXP-045 against MySQL 8.4. Each test gives <see cref="SecondGame"/> five cards with one marketplace, a current price, a
/// category and 30 closes, turns one of them into the case it needs, and runs the data-quality step and this step.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class SingleSourceGameEligibilityStepIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const int FirstCard = 900001;

    private const string RuleKey = "IndexationGate:SingleSourceGames:" + SecondGame.Slug + ":";

    private static readonly DateTime Now = DatabaseFixture.SampleNowUtc;

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        await SecondGame.AddAsync(fixture);
        await ExecuteAsync("INSERT INTO marketplaces (identifier, created_at_utc, connector_name, slug, name, website_url, marketplace_type, quote_currency_identifier, permission_status, is_displayed, is_enabled, includes_in_reference_price, sort_order) SELECT 900, created_at_utc, 'OneSource', 'one-source', 'One source', website_url, marketplace_type, quote_currency_identifier, permission_status, 1, 1, 1, 900 FROM marketplaces ORDER BY identifier LIMIT 1");
        await ExecuteAsync("INSERT INTO item_categories (identifier, created_at_utc, game_identifier, path, slug, name, item_count, sort_order) VALUES (900, '2026-12-01', 900, 'creatures', 'creatures', 'Creatures', 5, 1)");
        for (var card = FirstCard; card < FirstCard + 5; card++)
        {
            await ExecuteAsync(Invariant($"INSERT INTO items (identifier, created_at_utc, updated_at_utc, game_identifier, item_class_identifier, category_identifier, source_key, name, slug, status) VALUES ({card}, '2026-12-01', '2026-12-01', 900, 900, 900, 'card-{card}', 'Card {card}', 'card-{card}', 'Active')"));
            await ExecuteAsync(Invariant($"INSERT INTO item_variants (identifier, created_at_utc, item_identifier, game_identifier, slug, label, sort_order, status) VALUES ({card}, '2026-12-01', {card}, 900, 'standard', 'Standard', 0, 'Active')"));
            await ExecuteAsync(Invariant($"UPDATE items SET default_variant_identifier = {card} WHERE identifier = {card}"));
            await ExecuteAsync(Invariant($"INSERT INTO marketplace_listing_summaries (variant_identifier, marketplace_identifier, lowest_price, last_changed_at_utc, last_seen_at_utc) VALUES ({card}, 900, 2.5, '2027-01-01 10:00:00', '2027-01-01 10:00:00')"));
            var closes = string.Join(", ", Enumerable.Range(1, 30).Select(day => Invariant($"({card}, DATE_SUB('2027-01-01', INTERVAL {day} DAY), 2.5, 1, 0, 0)")));
            await ExecuteAsync("INSERT INTO reference_price_daily (variant_identifier, price_date, close_price, marketplace_count, total_quantity, listed_value) VALUES " + closes);
            await ExecuteAsync(Invariant($"INSERT INTO page_index_states (created_at_utc, page_type, game_identifier, entity_identifier, url_path, state, passes_data_quality, release_priority, content_changed_at_utc) VALUES ('2026-12-01', 'Item', 900, {card}, '/second-game/items/card-{card}/', 'NoIndex', 0, {card - FirstCard}, '2026-12-01')"));
        }
    }

    public async Task DisposeAsync()
    {
        await fixture.ResetAsync();
        await SecondGame.RemoveAsync(fixture);
    }

    [Theory]
    [InlineData("", "true", null)]
    [InlineData("DELETE FROM reference_price_daily WHERE variant_identifier = 900001 AND price_date = '2026-12-31'", "false", "29 of 30 days of history")]
    [InlineData("UPDATE marketplace_listing_summaries SET last_seen_at_utc = '2027-01-01 05:00:00' WHERE variant_identifier = 900001", "false", "0 of 1 marketplaces with a current price")]
    [InlineData("UPDATE items SET category_identifier = NULL WHERE identifier = 900001", "false", "no known category")]
    [InlineData("", "true", "no image")]
    public async Task ACardPassesWithOneCurrentMarketplaceThirtyDaysAndACategory(string change, string requiresImage, string? expectedReason)
    {
        // The image is the only thing the cards lack, so the first case gives the card one.
        if (expectedReason is null)
        {
            await ExecuteAsync("UPDATE items SET image_source_url = 'https://example.test/card.jpg' WHERE identifier = 900001");
        }

        if (change.Length > 0)
        {
            await ExecuteAsync(change);
        }

        await RunAsync((RuleKey + "RequiresImage", requiresImage));

        Assert.Equal(expectedReason ?? "passes", await ScalarAsync("SELECT IF(passes_data_quality = 1, 'passes', data_quality_reason) FROM page_index_states WHERE page_type = 'Item' AND entity_identifier = 900001"));
    }

    [Fact]
    public async Task AnotherGameKeepsTheThreeMarketplaceRule()
    {
        const string CounterStrikeRows = "SELECT GROUP_CONCAT(CONCAT_WS('|', identifier, passes_data_quality, data_quality_reason, data_quality_failed_since_date, cohort_identifier) ORDER BY identifier) FROM page_index_states WHERE game_identifier = 1 OR game_identifier IS NULL";
        await RunAsync();
        var before = await ScalarAsync(CounterStrikeRows);

        await RunAsync((RuleKey + "RequiresImage", "false"), (RuleKey + "CohortNumber", "990"));

        Assert.Equal(before, await ScalarAsync(CounterStrikeRows));
        Assert.Equal("5", await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE game_identifier = 900 AND passes_data_quality = 1"));
    }

    [Fact]
    public async Task PassingPagesEnterTheCohortUpToItsSizeAndASecondRunChangesNothing()
    {
        await ExecuteAsync("UPDATE release_cohorts SET size_limit = 3 WHERE cohort_number = 990");
        (string, string)[] settings = [(RuleKey + "RequiresImage", "false"), (RuleKey + "CohortNumber", "990"), ("IndexationGate:WriteBatchSize", "2")];

        await RunAsync(settings);

        const string Members = "SELECT GROUP_CONCAT(page.entity_identifier ORDER BY page.entity_identifier) FROM page_index_states AS page JOIN release_cohorts AS cohort ON cohort.identifier = page.cohort_identifier WHERE cohort.cohort_number = 990";
        const string Rows = "SELECT GROUP_CONCAT(CONCAT_WS('|', identifier, passes_data_quality, cohort_identifier, released_at_utc) ORDER BY identifier) FROM page_index_states";
        Assert.Equal("900003,900004,900005", await ScalarAsync(Members));
        Assert.Equal("Planned 3", await ScalarAsync("SELECT CONCAT(status, ' ', page_count) FROM release_cohorts WHERE cohort_number = 990"));
        var before = await ScalarAsync(Rows);

        await RunAsync(settings);

        Assert.Equal(before, await ScalarAsync(Rows));
        Assert.Equal("Planned 3", await ScalarAsync("SELECT CONCAT(status, ' ', page_count) FROM release_cohorts WHERE cohort_number = 990"));
    }

    [Theory]
    [InlineData("5", "1|1")]
    [InlineData("6", "0|0")]
    public async Task AnItemListWithEnoughPassingCardsPassesAndEntersTheCohortFirst(string minimum, string expected)
    {
        await ExecuteAsync("UPDATE release_cohorts SET size_limit = 1 WHERE cohort_number = 990");
        await ExecuteAsync("INSERT INTO page_index_states (created_at_utc, page_type, game_identifier, entity_identifier, url_path, state, passes_data_quality, release_priority, content_changed_at_utc) VALUES ('2026-12-01', 'ItemList', 900, 900, '/second-game/creatures/', 'NoIndex', 0, 0, '2026-12-01')");

        await RunAsync((RuleKey + "RequiresImage", "false"), (RuleKey + "CohortNumber", "990"), ("IndexationGate:Rules:ItemList:MinimumItemsCategory", minimum));

        Assert.Equal(expected, await ScalarAsync("SELECT CONCAT_WS('|', passes_data_quality, cohort_identifier IS NOT NULL) FROM page_index_states WHERE page_type = 'ItemList' AND entity_identifier = 900"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("true")]
    public async Task TheFragmentDefaultsAndAPausedGateWriteNothing(string? paused)
    {
        var before = await ScalarAsync("CHECKSUM TABLE page_index_states", 1);

        await RunStepAsync(paused is null
            ? []
            : [("IndexationGate:Paused", paused), (RuleKey + "RequiresImage", "false")]);

        Assert.Equal(before, await ScalarAsync("CHECKSUM TABLE page_index_states", 1));
    }

    /// <summary>Runs the data-quality step of ING-040 and then this step, as the job does.</summary>
    private async Task RunAsync(params (string Key, string Value)[] settings)
    {
        await RunStepAsync(settings, 200);
        await RunStepAsync(settings);
    }

    private async Task RunStepAsync((string Key, string Value)[] settings, int order = 250)
    {
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.SingleSourceGameEligibility.json"), optional: false)
            .AddInMemoryCollection(settings.ToDictionary(setting => setting.Key, setting => (string?)setting.Value))
            .Build();
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddIndexStateEvaluationJob(configuration);
            services.AddSingleSourceGameEligibility(configuration);
        });
        await using var scope = provider.CreateAsyncScope();
        var step = scope.ServiceProvider.GetServices<IIndexStateEvaluationStep>().Single(candidate => candidate.Order == order);
        string? position = null;
        do
        {
            position = (await step.ExecuteBatchAsync(Now, position, CancellationToken.None)).NextPosition;
        }
        while (position is not null);
    }

    private static string Invariant(FormattableString text) => FormattableString.Invariant(text);

    private async Task ExecuteAsync(string statement) => await ScalarAsync(statement);

    private async Task<string?> ScalarAsync(string statement, int ordinal = 0)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = "SET SESSION group_concat_max_len = 1000000; " + statement;
#pragma warning restore CA2100
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() && !reader.IsDBNull(ordinal) ? Convert.ToString(reader.GetValue(ordinal), CultureInfo.InvariantCulture) : null;
    }
}
