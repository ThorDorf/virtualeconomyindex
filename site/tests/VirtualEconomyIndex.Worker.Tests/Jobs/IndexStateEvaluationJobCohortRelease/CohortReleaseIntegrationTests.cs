using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJobCohortRelease;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexStateEvaluationJobCohortRelease;

/// <summary>
/// Step 300 against MySQL 8.4 (ING-050). Every test takes the sample pages out of the competition, sets all cohorts to Planned and
/// adds pages of its own, whose identifiers start at 900000.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CohortReleaseIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime Now = DatabaseFixture.SampleNowUtc.AddMinutes(10);

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        await ExecuteAsync("UPDATE page_index_states SET cohort_identifier = NULL, released_at_utc = NULL, game_update_identifier = NULL, passes_data_quality = 0");
        await ExecuteAsync("UPDATE release_cohorts SET status = 'Planned', opened_at_utc = NULL, page_count = 0");
        await ExecuteAsync("UPDATE game_updates SET published_at_utc = '2020-01-01 00:00:00'");
        await ExecuteAsync("DELETE FROM indexation_checks");
    }

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Without_an_open_cohort_and_with_the_switch_off_no_page_is_released()
    {
        await AddPagesAsync("Item", 5);

        Assert.Equal(0, await RunAsync());

        Assert.Equal(0, await ReleasedAsync());
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM release_cohorts WHERE status <> 'Planned'"));
    }

    [Fact]
    public async Task The_switch_opens_cohort_one_which_fills_by_priority_and_then_identifier_up_to_its_size()
    {
        await SizeAsync(1, 3);
        await RemoveLaterCohortsAsync();
        await AddPagesAsync("Item", 5);
        await ExecuteAsync("UPDATE page_index_states SET release_priority = 9 WHERE identifier = 900004");

        await RunAsync(("OpenFirstCohort", "true"));

        Assert.Equal("900001,900002,900004", await StringAsync(MembersOf(1)));
        Assert.Equal(3, await ScalarAsync("SELECT page_count FROM release_cohorts WHERE cohort_number = 1"));
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE cohort_identifier IS NOT NULL AND released_at_utc <> '2027-01-01 12:10:00'"));
    }

    [Fact]
    public async Task A_full_cohort_closes_and_the_next_one_opens_and_fills_in_the_same_run_and_a_second_run_changes_nothing()
    {
        await SizeAsync(1, 3);
        await AddPagesAsync("Item", 8);

        await RunAsync(("OpenFirstCohort", "true"), ("CohortFillBatchSize", "2"));

        Assert.Equal("900001,900002,900003", await StringAsync(MembersOf(1)));
        Assert.Equal("900004,900005,900006,900007,900008", await StringAsync(MembersOf(2)));
        Assert.Equal("Closed,Open,Planned", await StringAsync("SELECT GROUP_CONCAT(status ORDER BY cohort_number) FROM release_cohorts WHERE cohort_number <= 3"));

        var pages = await ChecksumAsync("page_index_states");
        var cohorts = await ChecksumAsync("release_cohorts");
        Assert.Equal(0, await RunAsync(("OpenFirstCohort", "true")));
        Assert.Equal(pages, await ChecksumAsync("page_index_states"));
        Assert.Equal(cohorts, await ChecksumAsync("release_cohorts"));
    }

    [Fact]
    public async Task Cohort_one_takes_no_more_than_its_quota_of_a_type()
    {
        await AddPagesAsync("Container", 45);
        await AddPagesAsync("Marketplace", 10, firstIdentifier: 901000);
        await AddPagesAsync("Item", 3, firstIdentifier: 902000);

        await RunAsync(("OpenFirstCohort", "true"));

        Assert.Equal(40, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE cohort_identifier IS NOT NULL AND page_type = 'Container'"));
        Assert.Equal(8, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE cohort_identifier IS NOT NULL AND page_type = 'Marketplace'"));
        Assert.Equal(3, await ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE cohort_identifier IS NOT NULL AND page_type = 'Item'"));
    }

    [Theory]
    [InlineData("inbound_link_count = 4")]
    [InlineData("inbound_link_count = NULL")]
    [InlineData("passes_data_quality = 0")]
    [InlineData("pruned_at_utc = '2026-12-01 00:00:00'")]
    public async Task A_page_that_does_not_qualify_waits(string change)
    {
        await AddPagesAsync("Item", 2);
        await ExecuteAsync($"UPDATE page_index_states SET {change} WHERE identifier = 900001");

        await RunAsync(("OpenFirstCohort", "true"));

        Assert.Equal("900002", await StringAsync(MembersOf(1)));
    }

    [Theory]
    [InlineData(3, "499", "500", false)]
    [InlineData(4, "500", "502", true)] // Two middle closes: the median is 501.
    [InlineData(4, "499", "501", false)] // The median is exactly 500, not above it.
    public async Task A_variant_needs_cohort_four_and_a_median_above_the_minimum(int openCohort, string lowerClose, string upperClose, bool expected)
    {
        var variant = await ScalarAsync(
            "SELECT MIN(variant.identifier) FROM item_variants AS variant JOIN items AS item ON item.identifier = variant.item_identifier "
            + "JOIN item_classes AS item_class ON item_class.identifier = item.item_class_identifier "
            + "WHERE item_class.class_key NOT IN ('Knife', 'Gloves') AND (SELECT COUNT(*) FROM reference_price_daily AS daily "
            + "WHERE daily.variant_identifier = variant.identifier AND daily.price_date BETWEEN '2026-12-02' AND '2026-12-31') = 30");
        await ExecuteAsync($"UPDATE reference_price_daily SET close_price = IF(DAY(price_date) % 2 = 0, {lowerClose}, {upperClose}) WHERE variant_identifier = {variant} AND price_date BETWEEN '2026-12-02' AND '2026-12-31'");
        await AddPagesAsync("Variant", 1);
        await ExecuteAsync($"DELETE FROM page_index_states WHERE page_type = 'Variant' AND entity_identifier = {variant}");
        await ExecuteAsync($"UPDATE page_index_states SET entity_identifier = {variant} WHERE identifier = 900001");
        await OpenAsync(openCohort);

        await RunAsync();

        Assert.Equal(expected ? 1 : 0, await ReleasedAsync());
    }

    [Fact]
    public async Task A_knife_variant_enters_cohort_four_at_any_price()
    {
        var variant = await ScalarAsync(
            "SELECT MIN(variant.identifier) FROM item_variants AS variant JOIN items AS item ON item.identifier = variant.item_identifier "
            + "JOIN item_classes AS item_class ON item_class.identifier = item.item_class_identifier WHERE item_class.class_key = 'Knife'");
        await ExecuteAsync($"DELETE FROM reference_price_daily WHERE variant_identifier = {variant}");
        await AddPagesAsync("Variant", 1);
        await ExecuteAsync($"DELETE FROM page_index_states WHERE page_type = 'Variant' AND entity_identifier = {variant}");
        await ExecuteAsync($"UPDATE page_index_states SET entity_identifier = {variant} WHERE identifier = 900001");
        await OpenAsync(4);

        await RunAsync();

        Assert.Equal(1, await ReleasedAsync());
    }

    [Fact]
    public async Task Release_day_pages_stop_at_the_maximum_and_do_not_count_in_the_cohort()
    {
        var update = await ScalarAsync("SELECT MIN(identifier) FROM game_updates");
        await ExecuteAsync($"UPDATE game_updates SET published_at_utc = '2026-12-31 18:00:00' WHERE identifier = {update}");
        await AddPagesAsync("Item", 70);
        await ExecuteAsync("UPDATE page_index_states SET inbound_link_count = 0 WHERE identifier >= 900000");
        await ExecuteAsync(
            "INSERT INTO game_update_entities (game_update_identifier, entity_type, entity_identifier) "
            + $"SELECT {update}, 'Item', entity_identifier FROM page_index_states WHERE identifier >= 900000");
        await ExecuteAsync("UPDATE page_index_states SET release_priority = 9 WHERE identifier = 900070");
        await OpenAsync(1);

        await RunAsync();
        await RunAsync();

        Assert.Equal(60, await ScalarAsync($"SELECT COUNT(*) FROM page_index_states WHERE game_update_identifier = {update} AND cohort_identifier IS NOT NULL"));
        Assert.Equal(1, await ScalarAsync($"SELECT COUNT(*) FROM page_index_states WHERE identifier = 900070 AND game_update_identifier = {update}"));
        Assert.Equal(0, await ScalarAsync("SELECT page_count FROM release_cohorts WHERE cohort_number = 1"));
    }

    [Theory]
    [InlineData("2027-01-01", "OpenNextCohort", false)]
    [InlineData("2026-12-31", "OpenNextCohort", true)]
    [InlineData("2026-12-31", "Hold", false)]
    public async Task With_the_threshold_the_next_cohort_waits_for_a_newer_check_that_allows_it(string openedOn, string decision, bool expected)
    {
        await SizeAsync(1, 2);
        await AddPagesAsync("Item", 3);
        await OpenAsync(1);
        await ExecuteAsync($"UPDATE release_cohorts SET opened_at_utc = '{openedOn} 05:00:00' WHERE cohort_number = 1");
        await AddCheckAsync("2026-12-30", "OpenNextCohort");
        await AddCheckAsync("2027-01-01", decision);

        await RunAsync(("Cohorts:RequireIndexationThreshold", "true"));

        Assert.Equal(expected ? "Closed" : "Open", await StringAsync("SELECT status FROM release_cohorts WHERE cohort_number = 1"));
        Assert.Equal(expected ? 3 : 2, await ReleasedAsync());
    }

    [Fact]
    public async Task A_paused_gate_changes_nothing()
    {
        await AddPagesAsync("Item", 3);
        await OpenAsync(1);

        Assert.Equal(0, await RunAsync(("Paused", "true"), ("OpenFirstCohort", "true")));

        Assert.Equal(0, await ReleasedAsync());
    }

    [Fact]
    public async Task A_page_keeps_its_cohort_when_a_later_cohort_is_open()
    {
        await AddPagesAsync("Item", 3);
        await ExecuteAsync("UPDATE page_index_states SET cohort_identifier = (SELECT identifier FROM release_cohorts WHERE cohort_number = 1), released_at_utc = '2026-12-01 00:00:00' WHERE identifier = 900001");
        await OpenAsync(2);

        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var second = (short)await ScalarAsync("SELECT identifier FROM release_cohorts WHERE cohort_number = 2");
        var added = await scope.ServiceProvider.GetRequiredService<ICohortReleaseStore>().AdmitAsync(second, [900001, 900002], Now, CancellationToken.None);

        Assert.Equal(1, added);
        Assert.Equal("900001", await StringAsync(MembersOf(1)));
        Assert.Equal("900002", await StringAsync(MembersOf(2)));
        Assert.Equal(1, await ScalarAsync("SELECT page_count FROM release_cohorts WHERE cohort_number = 2"));
    }

    private static string MembersOf(int cohortNumber) =>
        "SELECT GROUP_CONCAT(page.identifier ORDER BY page.identifier) FROM page_index_states AS page "
        + $"JOIN release_cohorts AS cohort ON cohort.identifier = page.cohort_identifier WHERE cohort.cohort_number = {cohortNumber}";

    private Task SizeAsync(int cohortNumber, int sizeLimit) =>
        ExecuteAsync($"UPDATE release_cohorts SET size_limit = {sizeLimit} WHERE cohort_number = {cohortNumber}");

    private Task RemoveLaterCohortsAsync() => ExecuteAsync("DELETE FROM release_cohorts WHERE cohort_number > 1");

    private async Task OpenAsync(int cohortNumber)
    {
        await ExecuteAsync($"UPDATE release_cohorts SET status = 'Closed', opened_at_utc = '2026-12-01 05:00:00' WHERE cohort_number < {cohortNumber}");
        await ExecuteAsync($"UPDATE release_cohorts SET status = 'Open', opened_at_utc = '2026-12-20 05:00:00' WHERE cohort_number = {cohortNumber}");
    }

    private Task AddCheckAsync(string checkDate, string decision) => ExecuteAsync(
        "INSERT INTO indexation_checks (cohort_identifier, check_date, source_name, decision, created_at_utc, submitted_page_count, indexed_page_count, crawled_not_indexed_page_count, discovered_not_indexed_page_count, indexed_share, crawled_not_indexed_share, cohort_age_days, passes_all_checks) "
        + $"SELECT identifier, '{checkDate}', 'ManualEntry', '{decision}', '2027-01-01 05:00:00', 0, 0, 0, 0, 0, 0, 0, 0 FROM release_cohorts WHERE cohort_number = 1");

    /// <summary>Pages that qualify: they pass data quality, have 10 inbound links and all have the same priority.</summary>
    private async Task AddPagesAsync(string pageType, int count, int firstIdentifier = 900001)
    {
        for (var identifier = firstIdentifier; identifier < firstIdentifier + count; identifier++)
        {
            await ExecuteAsync(
                "INSERT INTO page_index_states (identifier, page_type, entity_identifier, url_path, state, passes_data_quality, release_priority, inbound_link_count, content_changed_at_utc, created_at_utc) "
                + $"VALUES ({identifier}, '{pageType}', {identifier}, '/test/{identifier}/', 'NoIndex', 1, 1, 10, '2027-01-01 00:00:00', '2027-01-01 00:00:00')");
        }
    }

    private Task<long> ReleasedAsync() => ScalarAsync("SELECT COUNT(*) FROM page_index_states WHERE cohort_identifier IS NOT NULL");

    /// <summary>Runs the step to its end and returns the number of changes it reports.</summary>
    private async Task<int> RunAsync(params (string Key, string Value)[] settings)
    {
        await using var provider = CreateProvider(settings);
        await using var scope = provider.CreateAsyncScope();
        var step = scope.ServiceProvider.GetServices<IIndexStateEvaluationStep>().Single(candidate => candidate.Order == 300);
        var changed = 0;
        string? position = null;
        for (var call = 0; call < 100; call++)
        {
            var batch = await step.ExecuteBatchAsync(Now, position, CancellationToken.None);
            changed += batch.ChangedCount;
            position = batch.NextPosition;
            if (position is null)
            {
                return changed;
            }
        }

        throw new InvalidOperationException("The step did not finish in 100 batches.");
    }

    private ServiceProvider CreateProvider(params (string Key, string Value)[] settings)
    {
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.IndexStateCohortRelease.json"), optional: false)
            .AddInMemoryCollection(settings.ToDictionary(setting => $"IndexationGate:{setting.Key}", string? (setting) => setting.Value))
            .Build();
        return fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<IConfiguration>(configuration);
            services.AddIndexStateEvaluationJob(configuration);
            services.AddCohortRelease(configuration);
        });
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
