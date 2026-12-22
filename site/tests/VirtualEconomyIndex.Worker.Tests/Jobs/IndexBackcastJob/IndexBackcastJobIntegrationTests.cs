using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.IndexBackcastJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexBackcastJob;

/// <summary>
/// <c>IndexBackcastJob</c> against MySQL 8.4 with the sample data (rule 13): an index of two variants, constituted from
/// 2026-12-20, whose first daily value is that of 2026-12-20 and whose closes before it are of both history bases.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class IndexBackcastJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        var variants = await ListAsync("SELECT variant_identifier FROM reference_prices ORDER BY variant_identifier LIMIT 2");
        await ExecuteAsync(
            "INSERT INTO indexes (identifier, created_at_utc, slug, name, configuration_key, game_identifier, base_value, base_date, divisor, status) "
            + "VALUES (3, '2026-12-01 00:00:00', 'test-two', 'Test two', 'test-two', NULL, 1000, '2026-12-20', 0.05, 'Live')");
        await ExecuteAsync(
            "INSERT INTO index_values (index_identifier, granularity, period_start_utc, value, open_value, high_value, low_value, coverage_percent, constituent_count, is_final) "
            + "VALUES (3, 'Daily', '2026-12-20 00:00:00', 1111, 1111, 1111, 1111, 100, 2, 1)");
        foreach (var (variant, units, weight) in new[] { (variants[0], 2, 0.4m), (variants[1], 3, 0.6m) })
        {
            await ExecuteAsync(string.Create(
                CultureInfo.InvariantCulture,
                $"INSERT INTO index_constituents (index_identifier, effective_from_date, variant_identifier, effective_to_date, units, weight, position) VALUES (3, '2026-12-20', {variant}, NULL, {units}, {weight}, {units})"));
            await ExecuteAsync($"DELETE FROM reference_price_daily WHERE variant_identifier = {variant}");
            foreach (var (day, close, basis) in new[] { ("2026-12-17", 8, "Backcast"), ("2026-12-18", 9, "Backcast"), ("2026-12-19", 10, "Archive") })
            {
                await ExecuteAsync(
                    "INSERT INTO reference_price_daily (variant_identifier, price_date, open_price, high_price, low_price, close_price, marketplace_count, total_quantity, listed_value, history_basis) "
                    + string.Create(CultureInfo.InvariantCulture, $"VALUES ({variant}, '{day}', {close}, {close}, {close}, {close}, 1, 1, 0, '{basis}')"));
            }
        }
    }

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task The_days_before_the_first_value_are_final_and_a_second_run_changes_no_row()
    {
        await RunAsync();
        var values = await ValuesAsync();
        var eventCount = await ListAsync("SELECT COUNT(*) FROM cache_invalidation_events WHERE tag = 'index:3'");

        var second = await RunAsync();

        Assert.Equal(
            ["2026-12-17 800.0000 1", "2026-12-18 900.0000 1", "2026-12-19 1000.0000 1", "2026-12-20 1111.0000 1"],
            await ListAsync("SELECT CONCAT_WS(' ', DATE(period_start_utc), value, is_final) FROM index_values WHERE index_identifier = 3 AND granularity = 'Daily' ORDER BY period_start_utc"));
        Assert.Equal(0, second.ProcessedCount);
        Assert.Equal(values, await ValuesAsync());
        Assert.Equal(["1"], eventCount);
        Assert.Equal(eventCount, await ListAsync("SELECT COUNT(*) FROM cache_invalidation_events WHERE tag = 'index:3'"));
    }

    [Fact]
    public async Task Soon_after_the_constitution_the_days_before_it_are_written_again()
    {
        await RunAsync();
        await ExecuteAsync("UPDATE reference_price_daily SET close_price = 16 WHERE price_date = '2026-12-17' AND history_basis = 'Backcast' AND close_price = 8");

        await RunAsync(settlingDays: 60);

        Assert.Equal(
            ["2026-12-17 1600.0000", "2026-12-18 900.0000", "2026-12-19 1000.0000", "2026-12-20 1111.0000"],
            await ListAsync("SELECT CONCAT_WS(' ', DATE(period_start_utc), value) FROM index_values WHERE index_identifier = 3 AND granularity = 'Daily' ORDER BY period_start_utc"));
    }

    private async Task<JobStepResult> RunAsync(int settlingDays = 3)
    {
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.IndexCalculationJob.json"), optional: false)
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.IndexBackcastJob.json"), optional: false)
            .AddInMemoryCollection([new("IndexBackcast:SettlingDays", settlingDays.ToString(CultureInfo.InvariantCulture))])
            .Build();
        await using var provider = fixture.CreateServiceProvider(services => services.AddIndexBackcastJob(configuration));
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().Single(candidate => candidate.Name == "IndexBackcastJob");
        var now = DatabaseFixture.SampleNowUtc;
        var result = await job.RunStepAsync(new JobStepContext(1, now, now.AddSeconds(45), now, null, null), CancellationToken.None);
        Assert.True(result.IsComplete);
        return result;
    }

    private Task<List<string>> ValuesAsync() => ListAsync(
        "SELECT CONCAT_WS('|', index_identifier, granularity, period_start_utc, value, coverage_percent, constituent_count, is_final) FROM index_values ORDER BY index_identifier, granularity, period_start_utc");

    private async Task<List<string>> ListAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // Test-only statements built from constants and integer identifiers.
        await using var command = new MySqlCommand(statement, connection);
#pragma warning restore CA2100
        await using var reader = await command.ExecuteReaderAsync();
        var values = new List<string>();
        while (await reader.ReadAsync())
        {
            values.Add(Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture)!);
        }

        return values;
    }

    private async Task ExecuteAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // Test-only statements built from constants and integer identifiers.
        await using var command = new MySqlCommand(statement, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }
}
