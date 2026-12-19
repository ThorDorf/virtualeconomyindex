using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.DataRetentionJob;
using VirtualEconomyIndex.Worker.Scheduling;
using DataRetentionJobUnderTest = VirtualEconomyIndex.Worker.Jobs.DataRetentionJob.DataRetentionJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.DataRetentionJob;

/// <summary>ING-026 rule 13: the job runs twice on the sample database and the second run changes no row.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class DataRetentionJobIntegrationTests : IClassFixture<RetentionRuleIntegrationTests.ResetOnDispose>
{
    private readonly DatabaseFixture fixture;

    public DataRetentionJobIntegrationTests(DatabaseFixture fixture, RetentionRuleIntegrationTests.ResetOnDispose resetOnDispose)
    {
        this.fixture = fixture;
        resetOnDispose.Fixture = fixture;
    }

    [Fact]
    public async Task ASecondRunChangesNoRowAndTheDailyTablesAreNeverTouched()
    {
        await fixture.ResetAsync();
        var now = fixture.TimeProvider.GetUtcNow().UtcDateTime;
        await ExecuteAsync(
            $"INSERT INTO job_runs (created_at_utc, job_name, started_at_utc, status, processed_count, failed_count, host_name) VALUES ('2026-01-01 00:00:00', 'TestJob', '2026-01-01 00:00:00', 'Succeeded', 0, 0, 'test')");
        await ExecuteAsync(
            "INSERT INTO price_observations (variant_identifier, marketplace_identifier, observed_at_utc, price, quantity) VALUES (1, 1, '2026-01-01 00:00:00', 1.5, 3)");
        var dailyBefore = await CountAsync("price_rollups_daily") + await CountAsync("reference_price_daily") + await CountAsync("link_graph_reports");
        var sampleCountsBefore = await CountAsync("price_observations");

        await using var provider = fixture.CreateServiceProvider(services => services.AddDataRetentionJob(fixture.SampleConfiguration));
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetRequiredService<DataRetentionJobUnderTest>();
        var context = new JobStepContext(1, now, now.AddSeconds(45), now, null, null);

        var first = await job.RunStepAsync(context, CancellationToken.None);
        var afterFirst = await SnapshotAsync();
        var second = await job.RunStepAsync(context, CancellationToken.None);
        var afterSecond = await SnapshotAsync();

        Assert.True(first.IsComplete);
        Assert.True(first.ProcessedCount >= 2, first.Summary);
        Assert.True(second.IsComplete);
        Assert.Equal(0, second.ProcessedCount);
        Assert.Equal(0, second.FailedCount);
        Assert.Equal(afterFirst, afterSecond);
        Assert.Equal(dailyBefore, await CountAsync("price_rollups_daily") + await CountAsync("reference_price_daily") + await CountAsync("link_graph_reports"));
        Assert.True(await CountAsync("price_observations") < sampleCountsBefore);
        Assert.Equal(0, await CountAsync("job_runs WHERE started_at_utc < '2026-06-01'"));
    }

    [Fact]
    public void TheFragmentHoldsTheScheduleAndEveryRetentionKey()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.DataRetentionJob.json");
        var configuration = new ConfigurationBuilder().AddJsonFile(path, optional: false).Build();

        Assert.Equal("03:30", configuration["Jobs:DataRetentionJob:DailyAtUtc"]);
        Assert.Null(configuration["Jobs:DataRetentionJob:IntervalSeconds"]);
        foreach (var key in typeof(DataRetentionJobOptions).GetProperties().Where(property => property.PropertyType == typeof(int)).Select(property => property.Name))
        {
            Assert.False(string.IsNullOrEmpty(configuration[$"Retention:{key}"]), key);
        }

        Assert.Equal("14", configuration["Retention:RawObservationDays"]);
        Assert.Equal("90", configuration["Retention:HourlyRollupDays"]);
        Assert.Equal("10000", configuration["Retention:DeleteBatchSize"]);
        Assert.Equal("1", configuration["Retention:CacheInvalidationEventDays"]);
    }

    private async Task<string> SnapshotAsync()
    {
        var counts = new List<string>();
        foreach (var table in new[] { "price_observations", "job_runs", "index_values", "price_rollups_daily", "reference_price_daily" })
        {
            counts.Add($"{table}={await CountAsync(table)}");
        }

        return string.Join(';', counts);
    }

    private async Task ExecuteAsync(string statement)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using (var foreignKeys = new MySqlCommand("SET FOREIGN_KEY_CHECKS = 0", connection))
        {
            await foreignKeys.ExecuteNonQueryAsync();
        }

#pragma warning disable CA2100 // Test statements are constants built in this file.
        await using var command = new MySqlCommand(statement, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }

    private async Task<long> CountAsync(string tableAndCondition)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
#pragma warning disable CA2100 // The argument is a constant of this class.
        await using var command = new MySqlCommand($"SELECT COUNT(*) FROM {tableAndCondition}", connection);
#pragma warning restore CA2100
        return Convert.ToInt64(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }
}
