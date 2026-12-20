using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.IndexCalculationJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexCalculationJob;

/// <summary>
/// <c>IndexCalculationJob</c> against MySQL 8.4 with the launch schema and the sample data set (rule 13). The sample data has two
/// <c>Live</c> indexes (identifiers 1 and 2) with hourly values up to 12:00. Some tests add a third <c>Live</c> index
/// <c>test-three</c> (identifier 3, divisor 0.047) over three priced variants: units 2, 3 and 0.5 at prices 10, 5 and 31, so its
/// value is 50.5 ÷ 0.047 = 1074.468… → 1074.47. Each test starts from a freshly loaded sample data set.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class IndexCalculationJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const short TestIndex = 3;
    private static readonly DateTime SampleNow = DatabaseFixture.SampleNowUtc;

    private int[] variants = [];

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        variants = [.. (await ListAsync("SELECT variant_identifier FROM reference_prices WHERE price IS NOT NULL ORDER BY variant_identifier LIMIT 3")).Select(value => (int)value)];
        Assert.Equal(3, variants.Length);
    }

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Running_the_job_twice_over_the_sample_data_changes_no_row()
    {
        var clock = new FakeTimeProvider(SampleNow.AddMinutes(10));
        var first = await RunJobAsync(clock);
        var valueChecksum = await ChecksumAsync("index_values");
        var indexChecksum = await ChecksumAsync("indexes");
        var eventCount = await ScalarAsync("SELECT COUNT(*) FROM cache_invalidation_events");

        var second = await RunJobAsync(clock);

        Assert.Contains("2 published", first.Summary, StringComparison.Ordinal);
        Assert.Equal(first.Summary, second.Summary);
        Assert.Equal(valueChecksum, await ChecksumAsync("index_values"));
        Assert.Equal(indexChecksum, await ChecksumAsync("indexes"));
        Assert.Equal(eventCount, await ScalarAsync("SELECT COUNT(*) FROM cache_invalidation_events"));
    }

    [Fact]
    public async Task Two_runs_in_one_hour_leave_one_row_with_the_later_value()
    {
        await AddTestIndexAsync([0.5m, 0.3m, 0.2m]);
        var clock = new FakeTimeProvider(SampleNow.AddMinutes(5));
        await RunJobAsync(clock);
        await ExecuteAsync($"UPDATE reference_prices SET price = 12 WHERE variant_identifier = {variants[0]}");
        clock.Advance(TimeSpan.FromMinutes(45));

        await RunJobAsync(clock);

        Assert.Equal(1, await ScalarAsync($"SELECT COUNT(*) FROM index_values WHERE index_identifier = {TestIndex}"));
        Assert.Equal(1, await ScalarAsync("SELECT COUNT(*) FROM index_values WHERE index_identifier = 1 AND granularity = 'Hourly' AND period_start_utc = '2027-01-01 12:00:00'"));
        Assert.Equal(1, await ScalarAsync("SELECT COUNT(*) FROM index_values WHERE index_identifier = 2 AND granularity = 'Hourly' AND period_start_utc = '2027-01-01 12:00:00'"));
        // (2 × 12 + 3 × 5 + 0.5 × 31) ÷ 0.047 = 54.5 ÷ 0.047 = 1159.574… → 1159.57.
        Assert.Equal(new StoredValue(new DateTime(2027, 1, 1, 12, 0, 0), 1159.57m, 100m, 3, false), await ReadTestValueAsync());
        Assert.Equal(1159.57m, await DecimalAsync($"SELECT current_value FROM indexes WHERE identifier = {TestIndex}"));
        Assert.Equal(1, await ScalarAsync($"SELECT COUNT(*) FROM indexes WHERE identifier = {TestIndex} AND current_value_at_utc = '2027-01-01 12:50:00'"));
        Assert.Equal(2, await ScalarAsync($"SELECT COUNT(*) FROM cache_invalidation_events WHERE tag = 'index:{TestIndex}' AND purges_edge = 0"));
    }

    [Fact]
    public async Task A_three_constituent_index_gets_the_hand_computed_value_and_a_run_in_the_next_hour_adds_a_row()
    {
        await AddTestIndexAsync([0.5m, 0.3m, 0.2m]);
        var clock = new FakeTimeProvider(SampleNow.AddMinutes(20));

        await RunJobAsync(clock);
        clock.Advance(TimeSpan.FromHours(1));
        await RunJobAsync(clock);

        Assert.Equal(
            [new DateTime(2027, 1, 1, 12, 0, 0), new DateTime(2027, 1, 1, 13, 0, 0)],
            (await ListAsync($"SELECT UNIX_TIMESTAMP(period_start_utc) FROM index_values WHERE index_identifier = {TestIndex} ORDER BY period_start_utc"))
                .Select(seconds => DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime));
        Assert.Equal(1074.47m, await DecimalAsync($"SELECT value FROM index_values WHERE index_identifier = {TestIndex} AND period_start_utc = '2027-01-01 12:00:00'"));
        Assert.Equal(1074.47m, await DecimalAsync($"SELECT current_value FROM indexes WHERE identifier = {TestIndex}"));
    }

    [Fact]
    public async Task Coverage_of_85_percent_writes_nothing()
    {
        await AddTestIndexAsync([0.5m, 0.35m, 0.15m]);
        await RemoveReferencePriceAsync(variants[2], closeDaysAgo: 1);

        var result = await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)));

        Assert.Contains("test-three CoverageTooLow coverage 85.00%", result.Summary, StringComparison.Ordinal);
        Assert.Equal(0, await ScalarAsync($"SELECT COUNT(*) FROM index_values WHERE index_identifier = {TestIndex}"));
        Assert.Equal(1, await ScalarAsync($"SELECT COUNT(*) FROM indexes WHERE identifier = {TestIndex} AND current_value IS NULL AND current_value_at_utc IS NULL"));
        Assert.Equal(0, await ScalarAsync($"SELECT COUNT(*) FROM cache_invalidation_events WHERE tag = 'index:{TestIndex}'"));
    }

    [Fact]
    public async Task A_constituent_with_a_three_day_old_close_is_carried()
    {
        await AddTestIndexAsync([0.6m, 0.35m, 0.05m]);
        await RemoveReferencePriceAsync(variants[2], closeDaysAgo: 3);

        await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)));

        Assert.Equal(new StoredValue(new DateTime(2027, 1, 1, 12, 0, 0), 1074.47m, 95m, 3, false), await ReadTestValueAsync());
    }

    [Fact]
    public async Task A_constituent_whose_newest_close_is_eight_days_old_stops_the_value()
    {
        await AddTestIndexAsync([0.6m, 0.35m, 0.05m]);
        await RemoveReferencePriceAsync(variants[2], closeDaysAgo: 8);

        var result = await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)));

        Assert.Contains("test-three MissingPrice coverage 95.00%", result.Summary, StringComparison.Ordinal);
        Assert.Equal(0, await ScalarAsync($"SELECT COUNT(*) FROM index_values WHERE index_identifier = {TestIndex}"));
    }

    [Fact]
    public async Task A_closed_constituent_and_an_index_that_is_not_live_are_ignored()
    {
        await AddTestIndexAsync([0.5m, 0.3m, 0.2m]);
        await ExecuteAsync(
            "INSERT INTO index_constituents (index_identifier, effective_from_date, variant_identifier, effective_to_date, units, weight, position) "
            + $"VALUES ({TestIndex}, '2026-11-01', {variants[0]}, '2026-12-01', 1000, 1, 1)");
        await ExecuteAsync("UPDATE indexes SET status = 'Draft' WHERE identifier = 2");

        var result = await RunJobAsync(new FakeTimeProvider(SampleNow.AddMinutes(10)));

        Assert.Equal(1074.47m, (await ReadTestValueAsync()).Value);
        Assert.DoesNotContain("cs2-case-index", result.Summary, StringComparison.Ordinal);
        Assert.Contains("2 published", result.Summary, StringComparison.Ordinal);
    }

    private async Task AddTestIndexAsync(decimal[] weights)
    {
        await ExecuteAsync(
            "INSERT INTO indexes (identifier, created_at_utc, slug, name, configuration_key, game_identifier, base_value, base_date, divisor, status) "
            + $"VALUES ({TestIndex}, '2026-12-01 00:00:00', 'test-three', 'Test three', 'test-three', NULL, 1000, '2026-12-01', 0.047, 'Live')");
        decimal[] units = [2m, 3m, 0.5m];
        decimal[] prices = [10m, 5m, 31m];
        for (var position = 0; position < 3; position++)
        {
            await ExecuteAsync(string.Create(
                CultureInfo.InvariantCulture,
                $"INSERT INTO index_constituents (index_identifier, effective_from_date, variant_identifier, effective_to_date, units, weight, position) VALUES ({TestIndex}, '2026-12-01', {variants[position]}, NULL, {units[position]}, {weights[position]}, {position + 1})"));
            await ExecuteAsync(string.Create(
                CultureInfo.InvariantCulture,
                $"UPDATE reference_prices SET price = {prices[position]} WHERE variant_identifier = {variants[position]}"));
        }
    }

    /// <summary>Takes the reference price away and leaves a close of 31 as the newest daily row, <paramref name="closeDaysAgo"/> days before 2027-01-01.</summary>
    private async Task RemoveReferencePriceAsync(int variant, int closeDaysAgo)
    {
        var closeDate = new DateOnly(2027, 1, 1).AddDays(-closeDaysAgo).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        await ExecuteAsync($"UPDATE reference_prices SET price = NULL WHERE variant_identifier = {variant}");
        await ExecuteAsync($"DELETE FROM reference_price_daily WHERE variant_identifier = {variant} AND price_date > '{closeDate}'");
        await ExecuteAsync(
            "INSERT INTO reference_price_daily (variant_identifier, price_date, open_price, high_price, low_price, close_price, marketplace_count, total_quantity, listed_value) "
            + $"VALUES ({variant}, '{closeDate}', 31, 31, 31, 31, 3, 10, 310) ON DUPLICATE KEY UPDATE close_price = 31");
    }

    private async Task<JobStepResult> RunJobAsync(FakeTimeProvider clock)
    {
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Indexes:MinimumCoveragePercent"] = "90",
                ["Indexes:DecimalPlaces"] = "2",
                ["Indexes:MaximumCarryForwardDays"] = "7",
            })
            .Build();
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IConfiguration>(configuration);
            services.AddIndexCalculationJob(configuration);
        });
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().OfType<Job>().Single();
        var now = clock.GetUtcNow().UtcDateTime;

        var result = await job.RunStepAsync(new JobStepContext(1, now, now.AddSeconds(45), now, null, null), CancellationToken.None);

        Assert.True(result.IsComplete);
        return result;
    }

    private async Task<StoredValue> ReadTestValueAsync()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT period_start_utc, value, coverage_percent, constituent_count, is_final FROM index_values "
            + "WHERE index_identifier = @index AND granularity = 'Hourly'";
        command.Parameters.AddWithValue("@index", TestIndex);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        var value = new StoredValue(reader.GetDateTime(0), reader.GetDecimal(1), reader.GetDecimal(2), reader.GetInt16(3), reader.GetBoolean(4));
        Assert.False(await reader.ReadAsync());
        return value;
    }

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

    private sealed record StoredValue(DateTime PeriodStartUtc, decimal Value, decimal CoveragePercent, short ConstituentCount, bool IsFinal);
}
