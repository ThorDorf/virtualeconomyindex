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
/// <c>IndexDailyCloseJob</c> against MySQL 8.4 with the launch schema and the sample data set (rule 13). Most tests close
/// 2026-12-31 for a third <c>Live</c> index <c>test-three</c> (identifier 3, divisor 0.047) over three variants with units 2, 3 and
/// 0.5 and daily closes 10, 5 and 31 on that day, so its close is 50.5 ÷ 0.047 = 1074.468… → 1074.47. The clock stands at
/// 2027-01-01 00:10, the start of the job's morning window.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class IndexDailyCloseJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const short TestIndex = 3;
    private const string ClosedDay = "2026-12-31";
    private static readonly DateOnly Day = new(2026, 12, 31);
    private static readonly DateTime JobTime = new(2027, 1, 1, 0, 10, 0, DateTimeKind.Utc);

    private int[] variants = [];

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        variants = [.. (await ListAsync("SELECT variant_identifier FROM reference_prices WHERE price IS NOT NULL ORDER BY variant_identifier LIMIT 3")).Select(value => (int)value)];
        Assert.Equal(3, variants.Length);
        await ExecuteAsync("UPDATE marketplace_listing_summaries SET last_seen_at_utc = '2027-01-01 00:00:00'");
    }

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task The_close_is_the_hand_computed_value_final_with_the_previous_close_and_an_edge_purge()
    {
        await AddTestIndexAsync();

        var result = await CloseTestIndexAsync();

        Assert.Equal("Final", result.Outcome);
        Assert.Equal(new StoredClose(1074.47m, 100m, 3, true), await ReadCloseAsync());
        Assert.Equal(1074.47m, await DecimalAsync($"SELECT previous_close_value FROM indexes WHERE identifier = {TestIndex}"));
        Assert.Equal(1, await ScalarAsync($"SELECT COUNT(*) FROM cache_invalidation_events WHERE tag = 'index:{TestIndex}' AND purges_edge = 1"));
    }

    [Fact]
    public async Task A_nine_percent_move_against_the_previous_final_close_is_provisional()
    {
        await AddTestIndexAsync();
        await InsertDailyAsync("2026-12-30", 985m, isFinal: true);

        var result = await CloseTestIndexAsync();

        // (1074.47 − 985) ÷ 985 = 9.0832 % > 8 %.
        Assert.Equal("Provisional", result.Outcome);
        Assert.Equal(9.0832m, result.ChangePercent);
        Assert.Equal(new StoredClose(1074.47m, 100m, 3, false), await ReadCloseAsync());
        Assert.Equal(0, await ScalarAsync($"SELECT COUNT(*) FROM cache_invalidation_events WHERE tag = 'index:{TestIndex}'"));
    }

    [Fact]
    public async Task A_real_twelve_percent_move_becomes_final_after_two_more_closes_at_the_new_level()
    {
        await AddTestIndexAsync();
        await InsertDailyAsync("2026-12-28", 955m, isFinal: true);
        await InsertDailyAsync("2026-12-29", 1070m, isFinal: false);
        await InsertDailyAsync("2026-12-30", 1080m, isFinal: false);

        var result = await CloseTestIndexAsync();
        var rerun = await CloseTestIndexAsync();

        Assert.Equal("Final", result.Outcome);
        Assert.Equal("AlreadyFinal", rerun.Outcome);
        Assert.Equal(4, await ScalarAsync($"SELECT COUNT(*) FROM index_values WHERE index_identifier = {TestIndex} AND granularity = 'Daily' AND is_final = 1"));
    }

    [Fact]
    public async Task One_wrong_day_stays_provisional_when_the_next_close_is_back_at_the_old_level()
    {
        await AddTestIndexAsync();
        await InsertDailyAsync("2026-12-29", 1070m, isFinal: true);
        await InsertDailyAsync("2026-12-30", 1300m, isFinal: false);

        var result = await CloseTestIndexAsync();

        Assert.Equal("Final", result.Outcome);
        Assert.Equal(1, await ScalarAsync($"SELECT COUNT(*) FROM index_values WHERE index_identifier = {TestIndex} AND period_start_utc = '2026-12-30' AND is_final = 0"));
    }

    [Fact]
    public async Task A_final_close_survives_a_rerun_with_other_prices()
    {
        await AddTestIndexAsync();
        await CloseTestIndexAsync();
        await ExecuteAsync($"UPDATE reference_price_daily SET close_price = 20 WHERE variant_identifier = {variants[0]} AND price_date = '{ClosedDay}'");

        var result = await CloseTestIndexAsync();

        Assert.Equal("AlreadyFinal", result.Outcome);
        Assert.Equal(new StoredClose(1074.47m, 100m, 3, true), await ReadCloseAsync());
    }

    [Fact]
    public async Task A_rebalance_keeps_the_value_and_a_rerun_inserts_nothing()
    {
        await AddTestIndexAsync();
        var definition = new Dictionary<string, string?>
        {
            ["Indexes:Definitions:test-three:Name"] = "Test three",
            ["Indexes:Definitions:test-three:SelectionRule"] = TestSelectionRule.Name,
            ["Indexes:Definitions:test-three:Weighting"] = "Equal",
            ["Indexes:Definitions:test-three:RebalanceDayOfMonth"] = "1",
        };

        await CloseTestIndexAsync(definition);
        var constituentChecksum = await ChecksumAsync("index_constituents");
        var divisor = await DecimalAsync($"SELECT divisor FROM indexes WHERE identifier = {TestIndex}");
        await CloseTestIndexAsync(definition);

        Assert.Equal(3, await ScalarAsync($"SELECT COUNT(*) FROM index_constituents WHERE index_identifier = {TestIndex} AND effective_to_date = '{ClosedDay}'"));
        Assert.Equal(3, await ScalarAsync($"SELECT COUNT(*) FROM index_constituents WHERE index_identifier = {TestIndex} AND effective_from_date = '2027-01-01' AND effective_to_date IS NULL"));
        // Continuity: Σ units × close of 2026-12-31 ÷ new divisor equals the close of 2026-12-31.
        var valueAtNewConstituents = await DecimalAsync(
            "SELECT SUM(constituent.units * daily.close_price) / market_index.divisor FROM index_constituents AS constituent "
            + "JOIN reference_price_daily AS daily ON daily.variant_identifier = constituent.variant_identifier AND daily.price_date = '2026-12-31' "
            + "JOIN indexes AS market_index ON market_index.identifier = constituent.index_identifier "
            + $"WHERE constituent.index_identifier = {TestIndex} AND constituent.effective_to_date IS NULL");
        Assert.Equal(1074.47m, Math.Round(valueAtNewConstituents, 2));
        Assert.Equal(constituentChecksum, await ChecksumAsync("index_constituents"));
        Assert.Equal(divisor, await DecimalAsync($"SELECT divisor FROM indexes WHERE identifier = {TestIndex}"));
    }

    [Fact]
    public async Task A_constituent_without_a_close_for_eight_days_ends_and_the_value_is_kept()
    {
        await AddTestIndexAsync();
        await ExecuteAsync($"DELETE FROM reference_price_daily WHERE variant_identifier = {variants[2]} AND price_date > '2026-12-23'");
        await ExecuteAsync(
            "INSERT INTO reference_price_daily (variant_identifier, price_date, open_price, high_price, low_price, close_price, marketplace_count, total_quantity, listed_value) "
            + $"VALUES ({variants[2]}, '2026-12-23', 31, 31, 31, 31, 3, 10, 310) ON DUPLICATE KEY UPDATE close_price = 31");

        await CloseTestIndexAsync();

        Assert.Equal(1, await ScalarAsync($"SELECT COUNT(*) FROM index_constituents WHERE index_identifier = {TestIndex} AND variant_identifier = {variants[2]} AND effective_to_date = '{ClosedDay}'"));
        Assert.Equal(2, await ScalarAsync($"SELECT COUNT(*) FROM index_constituents WHERE index_identifier = {TestIndex} AND effective_to_date IS NULL"));
        var valueAfterRemoval = await DecimalAsync(
            "SELECT SUM(constituent.units * daily.close_price) / market_index.divisor FROM index_constituents AS constituent "
            + "JOIN reference_price_daily AS daily ON daily.variant_identifier = constituent.variant_identifier AND daily.price_date = '2026-12-31' "
            + "JOIN indexes AS market_index ON market_index.identifier = constituent.index_identifier "
            + $"WHERE constituent.index_identifier = {TestIndex} AND constituent.effective_to_date IS NULL");
        Assert.Equal(1074.47m, Math.Round(valueAfterRemoval, 2));

        await ExecuteAsync($"DELETE FROM index_values WHERE index_identifier = {TestIndex}");
        var next = await CloseTestIndexAsync();
        Assert.Equal(1074.47m, next.Close);
    }

    [Fact]
    public async Task Running_the_job_twice_changes_no_row()
    {
        await AddTestIndexAsync();
        var first = await RunJobAsync();
        var checksums = await ChecksumsAsync();
        var eventCount = await ScalarAsync("SELECT COUNT(*) FROM cache_invalidation_events");

        await RunJobAsync();

        Assert.Contains("Index closes of 2026-12-31", first.Summary, StringComparison.Ordinal);
        Assert.Equal(checksums, await ChecksumsAsync());
        Assert.Equal(eventCount, await ScalarAsync("SELECT COUNT(*) FROM cache_invalidation_events"));
    }

    [Fact]
    public async Task Before_the_morning_window_the_job_writes_nothing()
    {
        await AddTestIndexAsync();
        var checksums = await ChecksumsAsync();

        var result = await RunJobAsync(new DateTime(2027, 1, 1, 0, 5, 0, DateTimeKind.Utc));

        Assert.Equal("Outside the close window 00:10 to 06:00 UTC.", result.Summary);
        Assert.Equal(checksums, await ChecksumsAsync());
    }

    [Fact]
    public async Task After_the_morning_window_a_missing_close_is_made_up_for_and_an_existing_one_is_left_alone()
    {
        await AddTestIndexAsync();
        await InsertDailyAsync("2026-12-30", 985m, isFinal: true);

        var late = await RunJobAsync(new DateTime(2027, 1, 1, 14, 30, 0, DateTimeKind.Utc));
        var close = await ReadCloseAsync();
        var checksums = await ChecksumsAsync();
        var later = await RunJobAsync(new DateTime(2027, 1, 1, 15, 0, 0, DateTimeKind.Utc));

        Assert.Contains("test-three Provisional", late.Summary, StringComparison.Ordinal);
        Assert.False(close.IsFinal);
        Assert.Equal("Outside the close window 00:10 to 06:00 UTC.", later.Summary);
        Assert.Equal(checksums, await ChecksumsAsync());
    }

    [Fact]
    public async Task A_provisional_close_is_retried_and_a_final_day_is_skipped()
    {
        await AddTestIndexAsync();
        await InsertDailyAsync("2026-12-30", 985m, isFinal: true);
        await RunJobAsync();
        var provisional = await ReadCloseAsync();
        Assert.False(provisional.IsFinal);
        // The previous final close moves next to the provisional value, so the retry passes the change gate.
        await ExecuteAsync(string.Create(
            CultureInfo.InvariantCulture,
            $"UPDATE index_values SET value = {provisional.Value} WHERE index_identifier = {TestIndex} AND period_start_utc = '2026-12-30 00:00:00'"));

        var retry = await RunJobAsync(JobTime.AddMinutes(30));
        var afterFinal = await RunJobAsync(JobTime.AddMinutes(60));

        Assert.Contains("Index closes of 2026-12-31", retry.Summary, StringComparison.Ordinal);
        Assert.DoesNotContain("test-three Provisional", retry.Summary, StringComparison.Ordinal);
        Assert.True((await ReadCloseAsync()).IsFinal);
        Assert.Equal("Every index has a final close of 2026-12-31.", afterFinal.Summary);
    }

    [Theory]
    [InlineData(4, "NoCandidates", "Draft", 0, "2026-12-01")]
    [InlineData(3, "Constituted", "Live", 3, "2026-12-31")]
    public async Task A_new_index_starts_on_the_first_day_with_its_full_constituent_set(
        int constituentCount, string expectedOutcome, string expectedStatus, int expectedConstituents, string expectedBaseDate)
    {
        await AddTestIndexAsync();
        await ExecuteAsync($"DELETE FROM index_constituents WHERE index_identifier = {TestIndex}");
        await ExecuteAsync($"UPDATE indexes SET status = 'Draft' WHERE identifier = {TestIndex}");

        var result = await CloseTestIndexAsync(new Dictionary<string, string?>
        {
            ["Indexes:Definitions:test-three:Name"] = "Test three",
            ["Indexes:Definitions:test-three:SelectionRule"] = TestSelectionRule.Name,
            ["Indexes:Definitions:test-three:Weighting"] = "Equal",
            ["Indexes:Definitions:test-three:ConstituentCount"] = constituentCount.ToString(CultureInfo.InvariantCulture),
        });

        Assert.Equal(expectedOutcome, result.Outcome);
        Assert.Equal(expectedConstituents, await ScalarAsync($"SELECT COUNT(*) FROM index_constituents WHERE index_identifier = {TestIndex}"));
        Assert.Equal(1, await ScalarAsync($"SELECT COUNT(*) FROM indexes WHERE identifier = {TestIndex} AND status = '{expectedStatus}' AND base_date = '{expectedBaseDate}'"));
    }

    private async Task AddTestIndexAsync()
    {
        await ExecuteAsync(
            "INSERT INTO indexes (identifier, created_at_utc, slug, name, configuration_key, game_identifier, base_value, base_date, divisor, status) "
            + $"VALUES ({TestIndex}, '2026-12-01 00:00:00', 'test-three', 'Test three', 'test-three', NULL, 1000, '2026-12-01', 0.047, 'Live')");
        decimal[] units = [2m, 3m, 0.5m];
        decimal[] weights = [0.4m, 0.3m, 0.3m];
        decimal[] closes = [10m, 5m, 31m];
        for (var position = 0; position < 3; position++)
        {
            await ExecuteAsync(string.Create(
                CultureInfo.InvariantCulture,
                $"INSERT INTO index_constituents (index_identifier, effective_from_date, variant_identifier, effective_to_date, units, weight, position) VALUES ({TestIndex}, '2026-12-01', {variants[position]}, NULL, {units[position]}, {weights[position]}, {position + 1})"));
            await ExecuteAsync(string.Create(
                CultureInfo.InvariantCulture,
                $"INSERT INTO reference_price_daily (variant_identifier, price_date, open_price, high_price, low_price, close_price, marketplace_count, total_quantity, listed_value) VALUES ({variants[position]}, '{ClosedDay}', {closes[position]}, {closes[position]}, {closes[position]}, {closes[position]}, 3, 10, {closes[position] * 10}) ON DUPLICATE KEY UPDATE close_price = {closes[position]}"));
        }
    }

    private Task InsertDailyAsync(string day, decimal value, bool isFinal) =>
        ExecuteAsync(string.Create(
            CultureInfo.InvariantCulture,
            $"INSERT INTO index_values (index_identifier, granularity, period_start_utc, value, open_value, high_value, low_value, coverage_percent, constituent_count, is_final) VALUES ({TestIndex}, 'Daily', '{day} 00:00:00', {value}, {value}, {value}, {value}, 100, 3, {(isFinal ? 1 : 0)})"));

    private async Task<IndexCloseResult> CloseTestIndexAsync(IReadOnlyDictionary<string, string?>? extraConfiguration = null)
    {
        await using var provider = CreateProvider(extraConfiguration);
        await using var scope = provider.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IIndexDailyCloseStore>();
        var index = (await store.ReadIndexesAsync(CancellationToken.None)).Single(row => row.Identifier == TestIndex);
        return await scope.ServiceProvider.GetRequiredService<IndexDailyCloseCalculator>().CloseDayAsync(index, Day, CancellationToken.None);
    }

    private async Task<JobStepResult> RunJobAsync(DateTime? at = null)
    {
        var now = at ?? JobTime;
        await using var provider = CreateProvider(null, now);
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().OfType<Job>().Single();

        var result = await job.RunStepAsync(new JobStepContext(1, now, now.AddSeconds(45), now, null, null), CancellationToken.None);

        Assert.True(result.IsComplete);
        return result;
    }

    private ServiceProvider CreateProvider(IReadOnlyDictionary<string, string?>? extraConfiguration, DateTime? now = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Indexes:MinimumCoveragePercent"] = "90",
                ["Indexes:DecimalPlaces"] = "2",
                ["Indexes:MaximumCarryForwardDays"] = "7",
            })
            .AddInMemoryCollection(extraConfiguration ?? new Dictionary<string, string?>())
            .Build();
        var candidates = variants.Select((variant, position) => new IndexCandidate(variant, position + 1)).ToList();
        return fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(now ?? JobTime));
            services.AddSingleton<IConfiguration>(configuration);
            services.AddIndexDailyCloseJob(configuration);
            services.AddScoped<IIndexSelectionRule>(_ => new TestSelectionRule(candidates));
        });
    }

    private async Task<StoredClose> ReadCloseAsync()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT value, coverage_percent, constituent_count, is_final FROM index_values "
            + "WHERE index_identifier = @index AND granularity = 'Daily' AND period_start_utc = '2026-12-31 00:00:00'";
        command.Parameters.AddWithValue("@index", TestIndex);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        var close = new StoredClose(reader.GetDecimal(0), reader.GetDecimal(1), reader.GetInt16(2), reader.GetBoolean(3));
        Assert.False(await reader.ReadAsync());
        return close;
    }

    private async Task<string> ChecksumsAsync()
    {
        string[] tables = ["index_values", "index_constituents", "indexes", "reference_price_daily", "price_rollups_daily"];
        var values = new List<long>();
        foreach (var table in tables)
        {
            values.Add(await ChecksumAsync(table));
        }

        return string.Join(",", values);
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

    private sealed record StoredClose(decimal Value, decimal CoveragePercent, short ConstituentCount, bool IsFinal);

    private sealed class TestSelectionRule(IReadOnlyList<IndexCandidate> candidates) : IIndexSelectionRule
    {
        public const string Name = "TestSelection";

        public string SelectionRuleName => Name;

        public Task<IReadOnlyList<IndexCandidate>> SelectAsync(IndexDefinitionOptions definition, short indexIdentifier, DateOnly asOfDate, CancellationToken cancellationToken) =>
            Task.FromResult(candidates);
    }
}
