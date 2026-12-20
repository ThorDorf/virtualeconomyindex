using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.ContainerValuationJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.ContainerValuationJob.ContainerValuationJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ContainerValuationJob;

/// <summary>
/// <c>ContainerValuationJob</c> against MySQL 8.4 with the launch schema and the sample data set (rule 13). Each test starts
/// from a freshly loaded sample data set, anchored at 2027-01-01 12:00.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ContainerValuationJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime SampleNow = DatabaseFixture.SampleNowUtc;

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Running_the_job_twice_over_the_sample_data_changes_no_row()
    {
        var clock = new FakeTimeProvider(SampleNow);
        var first = await RunJobAsync(clock);
        var rowCount = await ScalarAsync("SELECT COUNT(*) FROM container_valuation_daily");
        var checksum = await ChecksumAsync("container_valuation_daily");

        var second = await RunJobAsync(clock);

        Assert.Equal(first.Summary, second.Summary);
        Assert.True(first.ProcessedCount > 0);
        Assert.Equal(rowCount, await ScalarAsync("SELECT COUNT(*) FROM container_valuation_daily"));
        Assert.Equal(checksum, await ChecksumAsync("container_valuation_daily"));
    }

    [Fact]
    public async Task The_job_writes_today_for_every_valued_container_with_the_cost_and_ratio_of_its_row()
    {
        var result = await RunJobAsync(new FakeTimeProvider(SampleNow));

        var todayRows = await ScalarAsync("SELECT COUNT(*) FROM container_valuation_daily WHERE valuation_date = '2027-01-01' AND calculated_at_utc = '2027-01-01 12:00:00'");
        Assert.Equal(result.ProcessedCount, todayRows);
        Assert.Equal(0, await ScalarAsync(
            "SELECT COUNT(*) FROM container_valuation_daily WHERE valuation_date = '2027-01-01' AND calculated_at_utc = '2027-01-01 12:00:00' "
            + "AND ABS(return_ratio - ROUND(expected_value / opening_cost, 4)) > 0.0001"));
    }

    [Fact]
    public async Task A_container_whose_reference_price_is_gone_gets_no_row_for_today()
    {
        var containerVariant = await ScalarAsync(
            "SELECT item.default_variant_identifier FROM containers AS container INNER JOIN items AS item ON item.identifier = container.item_identifier "
            + "ORDER BY container.identifier LIMIT 1");
        await ExecuteAsync($"DELETE FROM reference_prices WHERE variant_identifier = {containerVariant}");
        await ExecuteAsync("DELETE FROM container_valuation_daily WHERE container_identifier = 1 AND valuation_date = '2027-01-01'");

        var result = await RunJobAsync(new FakeTimeProvider(SampleNow));

        Assert.Equal("Valued 2 containers; skipped 1 for missing prices.", result.Summary);
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM container_valuation_daily WHERE container_identifier = 1 AND valuation_date = '2027-01-01'"));
        Assert.Equal(2, await ScalarAsync("SELECT COUNT(*) FROM container_valuation_daily WHERE valuation_date = '2027-01-01' AND calculated_at_utc = '2027-01-01 12:00:00'"));
    }

    private async Task<JobStepResult> RunJobAsync(FakeTimeProvider clock)
    {
        var configuration = new ConfigurationBuilder().AddConfiguration(fixture.SampleConfiguration).Build();
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddContainerValuationJob(configuration);
            services.AddSingleton<IConfiguration>(configuration);
        });
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().OfType<Job>().Single();
        var now = clock.GetUtcNow().UtcDateTime;

        var result = await job.RunStepAsync(new JobStepContext(1, now, now.AddMinutes(10), now, null, null), CancellationToken.None);

        Assert.True(result.IsComplete);
        return result;
    }

    private async Task<long> ScalarAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants.
        command.CommandText = statement;
#pragma warning restore CA2100
        return Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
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
