using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling.ConnectorPollingJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Polling;

/// <summary>The kill switch stops a snapshot prepared in steps where it is (architecture section 5.2, decision DATA-9).</summary>
public sealed class ConnectorPollingJobSnapshotKillSwitchTests
{
    private const string ConnectorName = "PreparingKillSwitchConnector";
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task A_disabled_preparing_connector_is_never_asked_to_prepare_and_nothing_is_recorded()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"Connectors:{ConnectorName}:Enabled"] = "false",
                [$"Connectors:{ConnectorName}:BaseAddress"] = "https://example.test/",
                [$"Connectors:{ConnectorName}:PollingIntervalSeconds"] = "300",
                [$"Connectors:{ConnectorName}:RateLimit:TokenLimit"] = "1",
                [$"Connectors:{ConnectorName}:RateLimit:TokensPerPeriod"] = "1",
                [$"Connectors:{ConnectorName}:RateLimit:PeriodSeconds"] = "60",
            })
            .Build();
        var connector = new PreparingScriptedConnector(ConnectorName, new ConnectorCapabilities(ReturnsCompleteSnapshot: true, RequiresItemList: false));
        connector.Preparations.Enqueue(new SnapshotPreparation(SnapshotPreparationStatus.Ready, "cursor", 1, 1, "ready"));
        var healthRecorder = new RecordingHealthRecorder { StoredResumeCursor = "cursor-before" };
        var writer = new RecordingObservationChangeWriter();
        var services = OfflineServices.Create(configuration, healthRecorder, writer, new EmptyVariantMatcher());
        services.AddSingleton<IMarketplaceConnector>(connector);
        services.AddConnectorHttpClient(configuration, ConnectorName);
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var job = Assert.Single(scope.ServiceProvider.GetRequiredService<ConnectorPollingJobSource>().CreateJobs());

        var result = await job.RunStepAsync(new JobStepContext(1, Now, Now.AddSeconds(45), Now, null, null), CancellationToken.None);

        Assert.True(result.IsComplete);
        Assert.Equal(Job.DisabledSummary, result.Summary);
        Assert.Empty(connector.PreparationCalls);
        Assert.Equal(0, connector.FetchCallCount);
        Assert.Empty(writer.Batches);
        Assert.Empty(healthRecorder.Outcomes);
        Assert.Empty(healthRecorder.InProgressAttempts);
        Assert.Equal("cursor-before", healthRecorder.StoredResumeCursor);
    }
}
