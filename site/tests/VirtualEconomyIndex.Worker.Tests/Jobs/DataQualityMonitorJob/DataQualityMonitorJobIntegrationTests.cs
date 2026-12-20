using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob;
using VirtualEconomyIndex.Worker.Scheduling;
using VirtualEconomyIndex.Worker.Tests.Jobs.PipelineProof;
using VirtualEconomyIndex.Worker.Tests.Scheduling.Running;
using Job = VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob.DataQualityMonitorJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.DataQualityMonitorJob;

/// <summary>
/// <c>DataQualityMonitorJob</c> against MySQL 8.4 with the launch schema and the sample data set (rule 13): the statements of the
/// store run, two runs change no row, and planted trouble is found.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class DataQualityMonitorJobIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly string[] ReadTables =
    [
        "job_runs", "job_state", "connector_health", "marketplaces", "marketplace_listing_summaries", "reference_prices",
        "application_log", "cache_invalidation_events",
    ];

    private static readonly DateTime SampleNow = DatabaseFixture.SampleNowUtc;

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Running_the_job_twice_over_the_sample_data_changes_no_row()
    {
        var first = await RunJobAsync(new CapturingLoggerProvider());
        var checksums = await ChecksumsAsync();

        var second = await RunJobAsync(new CapturingLoggerProvider());

        Assert.Equal(6, first.ProcessedCount);
        Assert.Equal(6, second.ProcessedCount);
        Assert.Equal(first.FailedCount, second.FailedCount);
        Assert.Equal(checksums, await ChecksumsAsync());
    }

    [Fact]
    public async Task A_stale_connector_and_a_failing_job_are_found_as_critical_findings()
    {
        await ExecuteAsync(
            "UPDATE connector_health SET last_success_at_utc = '2027-01-01 11:48:00' "
            + "WHERE connector_name = (SELECT connector_name FROM marketplaces ORDER BY identifier LIMIT 1)");
        var connectorName = await TextAsync("SELECT connector_name FROM marketplaces ORDER BY identifier LIMIT 1");
        for (var position = 0; position < 3; position++)
        {
            await ExecuteAsync(
                "INSERT INTO job_runs (created_at_utc, job_name, started_at_utc, finished_at_utc, status, processed_count, failed_count, host_name) "
                + string.Create(CultureInfo.InvariantCulture, $"VALUES ('2027-01-01 11:0{position}:00', 'FailingProofJob', '2027-01-01 11:0{position}:00', '2027-01-01 11:0{position}:30', 'Failed', 0, 0, 'test')"));
        }

        var logs = new CapturingLoggerProvider();
        var result = await RunJobAsync(logs, connectorName);

        Assert.True(result.FailedCount >= 2);
        Assert.Contains(logs.Entries, entry => entry.Level == LogLevel.Critical && entry.Message.Contains(connectorName, StringComparison.Ordinal));
        Assert.Contains(logs.Entries, entry => entry.Level == LogLevel.Critical && entry.Message.Contains("FailingProofJob", StringComparison.Ordinal));
    }

    private async Task<JobStepResult> RunJobAsync(CapturingLoggerProvider logs, string? enabledConnectorName = null)
    {
        var clock = new FakeTimeProvider(SampleNow);
        var overrides = new Dictionary<string, string?>();
        if (enabledConnectorName is not null)
        {
            overrides[$"Connectors:{enabledConnectorName}:Enabled"] = "true";
            overrides[$"Connectors:{enabledConnectorName}:BaseAddress"] = "https://example.invalid";
            overrides[$"Connectors:{enabledConnectorName}:PollingIntervalSeconds"] = "60";
        }

        var configuration = new ConfigurationBuilder().AddConfiguration(fixture.SampleConfiguration).AddInMemoryCollection(overrides).Build();
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IConfiguration>(configuration);
            services.AddLogging(builder => builder.AddProvider(logs).SetMinimumLevel(LogLevel.Trace));
            if (enabledConnectorName is not null)
            {
                services.AddSingleton<IMarketplaceConnector>(new ProofConnector(enabledConnectorName));
                services.AddOptions<ConnectorOptions>(enabledConnectorName).Bind(configuration.GetSection($"Connectors:{enabledConnectorName}"));
                services.AddScoped<IEnabledConnectorSource, EnabledConnectorSource>();
            }
            else
            {
                services.AddSingleton<IEnabledConnectorSource>(new FakeEnabledConnectorSource());
            }

            services.AddDataQualityMonitorJob(configuration);
        });
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().OfType<Job>().Single();
        var now = clock.GetUtcNow().UtcDateTime;

        var result = await job.RunStepAsync(new JobStepContext(1, now, now.AddMinutes(10), now, null, null), CancellationToken.None);

        Assert.True(result.IsComplete);
        Assert.DoesNotContain(logs.Entries, entry => entry.Level == LogLevel.Error);
        return result;
    }

    private async Task<IReadOnlyList<long>> ChecksumsAsync()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        var checksums = new List<long>();
        foreach (var tableName in ReadTables)
        {
            await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Fixed table names from the list above.
            command.CommandText = $"CHECKSUM TABLE {tableName}";
#pragma warning restore CA2100
            await using var reader = await command.ExecuteReaderAsync();
            await reader.ReadAsync();
            checksums.Add(reader.GetInt64(1));
        }

        return checksums;
    }

    private async Task ExecuteAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only statements built from constants and integers.
        command.CommandText = statement;
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }

    private async Task<string> TextAsync(string statement)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Test-only constant statement.
        command.CommandText = statement;
#pragma warning restore CA2100
        return Convert.ToString(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture)!;
    }
}
