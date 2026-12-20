using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob.IndexDailyCloseJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexDailyCloseJob;

/// <summary>
/// <c>IndexDailyCloseJob</c> against MySQL 8.4 with the launch schema and the sample data set (rule 13). The job runs at
/// 2027-01-01 12:10 and closes 2026-12-31, which the sample data already closed as final for its two indexes. Some tests add a
/// <c>Live</c> index <c>test-three</c> (identifier 3, divisor 0.047) over three variants with units 2, 3 and 0.5 whose last hourly
/// reference prices of 2026-12-31 are 10, 5 and 31, so its close is 50.5 ÷ 0.047 = 1074.468… → 1074.47. Its definition
/// rebalances on day 1, so 2027-01-01 is a rebalance day, unless a test switches that off. Each test starts from a freshly loaded
/// sample data set.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class IndexDailyCloseJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const short TestIndex = 3;
    private static readonly DateTime RunAt = DatabaseFixture.SampleNowUtc.AddMinutes(10);

    private int[] variants = [];

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        variants = [.. (await ListAsync(
            "SELECT variant_identifier FROM reference_prices WHERE price IS NOT NULL ORDER BY variant_identifier LIMIT 3")).Select(value => (int)value)];
        Assert.Equal(3, variants.Length);
    }

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Running_the_job_twice_over_the_sample_data_changes_no_row()
    {
        var first = await RunJobAsync(rebalanceDayOfMonth: "1");
        var checksums = await ChecksumsAsync();

        var second = await RunJobAsync(rebalanceDayOfMonth: "1");

        Assert.Contains("AlreadyFinal", first.Summary, StringComparison.Ordinal);
        Assert.Equal(first.Summary, second.Summary);
        Assert.Equal(checksums, await ChecksumsAsync());
    }

    [Fact]
    public async Task A_test_index_is_closed_final_and_rebalanced_and_a_rerun_changes_no_row()
    {
        await AddTestIndexAsync(previousFinalClose: 1070m);

        var first = await RunJobAsync(rebalanceDayOfMonth: "1");
        var checksums = await ChecksumsAsync();
        var second = await RunJobAsync(rebalanceDayOfMonth: "1");

        Assert.Contains("test-three Final 1074.47 change 0.42% gate passed", first.Summary, StringComparison.Ordinal);
        Assert.Contains("Rebalanced", first.Summary, StringComparison.Ordinal);
        Assert.Contains("test-three AlreadyFinal 1074.47", second.Summary, StringComparison.Ordinal);
        Assert.Equal(checksums, await ChecksumsAsync());
        Assert.Equal(1, await ScalarAsync($"SELECT COUNT(*) FROM index_values WHERE index_identifier = {TestIndex} AND granularity = 'Daily' AND period_start_utc = '2026-12-31 00:00:00' AND value = 1074.47 AND is_final = 1 AND coverage_percent = 100 AND constituent_count = 3"));
        Assert.Equal(1074.47m, await DecimalAsync($"SELECT previous_close_value FROM indexes WHERE identifier = {TestIndex}"));
        Assert.True(await ScalarAsync($"SELECT COUNT(*) FROM cache_invalidation_events WHERE tag = 'index:{TestIndex}' AND purges_edge = 1") > 0);
        Assert.Equal(3, await ScalarAsync($"SELECT COUNT(*) FROM index_constituents WHERE index_identifier = {TestIndex} AND effective_to_date = '2026-12-31'"));
        Assert.Equal(3, await ScalarAsync($"SELECT COUNT(*) FROM index_constituents WHERE index_identifier = {TestIndex} AND effective_from_date = '2027-01-01' AND effective_to_date IS NULL"));
        // The new units and divisor give the close back at the closes of 2026-12-31.
        Assert.Equal(1074.47m, Math.Round(await CurrentValueAtCloseAsync(), 2, MidpointRounding.AwayFromZero));
    }

    [Fact]
    public async Task A_nine_percent_move_stores_a_provisional_close_that_a_rerun_with_new_prices_replaces()
    {
        await AddTestIndexAsync(previousFinalClose: 985.75m);

        var first = await RunJobAsync(rebalanceDayOfMonth: "0");
        await SetLastHourlyPriceAsync(variants[0], 10.1m);
        await RunJobAsync(rebalanceDayOfMonth: "0");

        Assert.Contains("test-three Provisional 1074.47 change 9.00% gate failed", first.Summary, StringComparison.Ordinal);
        // (2 × 10.1 + 3 × 5 + 0.5 × 31) ÷ 0.047 = 50.7 ÷ 0.047 = 1078.723… → 1078.72.
        Assert.Equal(1, await ScalarAsync($"SELECT COUNT(*) FROM index_values WHERE index_identifier = {TestIndex} AND granularity = 'Daily' AND value = 1078.72 AND is_final = 0"));
        Assert.Equal(1, await ScalarAsync($"SELECT COUNT(*) FROM indexes WHERE identifier = {TestIndex} AND previous_close_value IS NULL"));
    }

    [Fact]
    public async Task A_final_close_survives_a_rerun_with_different_prices()
    {
        await AddTestIndexAsync(previousFinalClose: 1070m);
        await RunJobAsync(rebalanceDayOfMonth: "0");
        await SetLastHourlyPriceAsync(variants[0], 20m);

        var rerun = await RunJobAsync(rebalanceDayOfMonth: "0");

        Assert.Contains("test-three AlreadyFinal 1074.47", rerun.Summary, StringComparison.Ordinal);
        Assert.Equal(1074.47m, await DecimalAsync($"SELECT value FROM index_values WHERE index_identifier = {TestIndex} AND granularity = 'Daily' AND period_start_utc = '2026-12-31 00:00:00'"));
    }

    [Fact]
    public async Task A_constituent_without_a_price_for_eight_days_is_removed_and_the_value_is_kept()
    {
        await AddTestIndexAsync(previousFinalClose: 1070m);
        await ExecuteAsync($"DELETE FROM reference_price_hourly WHERE variant_identifier = {variants[2]} AND bucket_start_utc >= '2026-12-23 00:00:00'");
        await ExecuteAsync(
            "INSERT INTO reference_price_hourly (variant_identifier, bucket_start_utc, price, marketplace_count, total_quantity) "
            + $"VALUES ({variants[2]}, '2026-12-23 10:00:00', NULL, 0, 0)");
        await ExecuteAsync($"UPDATE reference_price_daily SET close_price = 31 WHERE variant_identifier = {variants[2]} AND price_date = '2026-12-30'");

        var result = await RunJobAsync(rebalanceDayOfMonth: "0");

        Assert.Contains("test-three Provisional 1074.47", result.Summary, StringComparison.Ordinal);
        Assert.Contains("removed 1", result.Summary, StringComparison.Ordinal);
        Assert.Equal(1, await ScalarAsync($"SELECT COUNT(*) FROM index_constituents WHERE index_identifier = {TestIndex} AND variant_identifier = {variants[2]} AND effective_to_date = '2026-12-31'"));
        Assert.Equal(2, await ScalarAsync($"SELECT COUNT(*) FROM index_constituents WHERE index_identifier = {TestIndex} AND effective_to_date IS NULL"));
        Assert.Equal(1074.47m, Math.Round(await CurrentValueAtCloseAsync(), 2, MidpointRounding.AwayFromZero));

        var checksums = await ChecksumsAsync();
        await RunJobAsync(rebalanceDayOfMonth: "0");
        Assert.Equal(checksums, await ChecksumsAsync());
    }

    /// <summary>Adds <c>test-three</c> with a final close of 2026-12-30 and sets the last hourly prices of 2026-12-31 to 10, 5 and 31.</summary>
    private async Task AddTestIndexAsync(decimal previousFinalClose)
    {
        await ExecuteAsync(
            "INSERT INTO indexes (identifier, created_at_utc, slug, name, configuration_key, game_identifier, base_value, base_date, divisor, status) "
            + $"VALUES ({TestIndex}, '2026-12-01 00:00:00', 'test-three', 'Test three', 'test-three', NULL, 1000, '2026-12-01', 0.047, 'Live')");
        await ExecuteAsync(string.Create(
            CultureInfo.InvariantCulture,
            $"INSERT INTO index_values (index_identifier, granularity, period_start_utc, value, open_value, high_value, low_value, coverage_percent, constituent_count, is_final) VALUES ({TestIndex}, 'Daily', '2026-12-30 00:00:00', {previousFinalClose}, {previousFinalClose}, {previousFinalClose}, {previousFinalClose}, 100, 3, 1)"));
        decimal[] units = [2m, 3m, 0.5m];
        decimal[] weights = [0.5m, 0.3m, 0.2m];
        decimal[] prices = [10m, 5m, 31m];
        for (var position = 0; position < 3; position++)
        {
            await ExecuteAsync(string.Create(
                CultureInfo.InvariantCulture,
                $"INSERT INTO index_constituents (index_identifier, effective_from_date, variant_identifier, effective_to_date, units, weight, position) VALUES ({TestIndex}, '2026-12-01', {variants[position]}, NULL, {units[position]}, {weights[position]}, {position + 1})"));
            await SetLastHourlyPriceAsync(variants[position], prices[position]);
        }
    }

    /// <summary>Makes <paramref name="price"/> the last hourly reference price of 2026-12-31 (23:00), so the recomputed close of the day is it.</summary>
    private Task SetLastHourlyPriceAsync(int variant, decimal price) =>
        ExecuteAsync(string.Create(
            CultureInfo.InvariantCulture,
            $"INSERT INTO reference_price_hourly (variant_identifier, bucket_start_utc, price, marketplace_count, total_quantity) VALUES ({variant}, '2026-12-31 23:00:00', {price}, 3, 10) AS incoming ON DUPLICATE KEY UPDATE price = incoming.price"));

    private async Task<JobStepResult> RunJobAsync(string rebalanceDayOfMonth)
    {
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Indexes:MinimumCoveragePercent"] = "90",
                ["Indexes:DecimalPlaces"] = "2",
                ["Indexes:MaximumCarryForwardDays"] = "7",
                ["Distribution:QualityGate:MinimumPricedConstituentPercent"] = "90",
                ["Distribution:QualityGate:MinimumLiveMarketplaces"] = "3",
                ["Distribution:QualityGate:MaximumAbsoluteDailyChangePercent"] = "8",
                ["Indexes:Definitions:test-three:Name"] = "Test three",
                ["Indexes:Definitions:test-three:SelectionRule"] = "TestThree",
                ["Indexes:Definitions:test-three:Weighting"] = "Equal",
                ["Indexes:Definitions:test-three:RebalanceDayOfMonth"] = rebalanceDayOfMonth,
            })
            .Build();
        var clock = new FakeTimeProvider(new DateTimeOffset(RunAt));
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IConfiguration>(configuration);
            services.AddScoped<IIndexSelectionRule>(_ => new FakeSelectionRule(
                "TestThree",
                [new IndexCandidate(variants[0], 1m), new IndexCandidate(variants[1], 1m), new IndexCandidate(variants[2], 1m)]));
            services.AddIndexDailyCloseJob(configuration);
        });
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().OfType<Job>().Single();

        var result = await job.RunStepAsync(new JobStepContext(1, RunAt, RunAt.AddSeconds(45), RunAt, null, null), CancellationToken.None);

        Assert.True(result.IsComplete);
        return result;
    }

    /// <summary>Σ units × close of 2026-12-31 ÷ divisor over the current constituents of the test index.</summary>
    private async Task<decimal> CurrentValueAtCloseAsync() =>
        await DecimalAsync(
            "SELECT SUM(constituent.units * daily.close_price) / market_index.divisor "
            + "FROM index_constituents AS constituent "
            + "JOIN reference_price_daily AS daily ON daily.variant_identifier = constituent.variant_identifier AND daily.price_date = '2026-12-31' "
            + "JOIN indexes AS market_index ON market_index.identifier = constituent.index_identifier "
            + $"WHERE constituent.index_identifier = {TestIndex} AND constituent.effective_to_date IS NULL "
            + "GROUP BY market_index.divisor");

    private async Task<long[]> ChecksumsAsync() =>
    [
        await ChecksumAsync("index_values"),
        await ChecksumAsync("indexes"),
        await ChecksumAsync("index_constituents"),
        await ChecksumAsync("reference_price_daily"),
        await ScalarAsync("SELECT COUNT(*) FROM cache_invalidation_events"),
    ];

    private async Task<long> ScalarAsync(string statement) =>
        Convert.ToInt64(await ScalarObjectAsync(statement), CultureInfo.InvariantCulture);

    private async Task<decimal> DecimalAsync(string statement) =>
        Convert.ToDecimal(await ScalarObjectAsync(statement), CultureInfo.InvariantCulture);

    private async Task<object?> ScalarObjectAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants and integer identifiers.
        command.CommandText = statement;
#pragma warning restore CA2100
        return await command.ExecuteScalarAsync();
    }

    private async Task<List<long>> ListAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants and integer identifiers.
        command.CommandText = statement;
#pragma warning restore CA2100
        var values = new List<long>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            values.Add(Convert.ToInt64(reader.GetValue(0), CultureInfo.InvariantCulture));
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
        await reader.ReadAsync();
        return reader.GetInt64(1);
    }

    private async Task ExecuteAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants and integer identifiers.
        command.CommandText = statement;
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }
}
