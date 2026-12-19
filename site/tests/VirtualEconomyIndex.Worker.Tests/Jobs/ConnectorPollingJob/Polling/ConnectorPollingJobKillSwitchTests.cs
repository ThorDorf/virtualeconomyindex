using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling.ConnectorPollingJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Polling;

/// <summary>The kill switch <c>Connectors:&lt;ConnectorName&gt;:Enabled</c> (architecture section 5.2 step 1, DATA-4).</summary>
public sealed class ConnectorPollingJobKillSwitchTests
{
    private const string ConnectorName = "KillSwitchConnector";
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task A_disabled_connector_is_never_fetched_and_nothing_is_written_or_recorded()
    {
        var configuration = Configuration(enabled: false);
        var connector = new ScriptedConnector(ConnectorName, new ConnectorCapabilities(ReturnsCompleteSnapshot: true, RequiresItemList: false));
        connector.Observations.Add(new MarketplaceObservation("AK-47 | Redline (Field-Tested)", null, 10m, "USD", 1, null, null, null, null, Now, null));
        var healthRecorder = new RecordingHealthRecorder();
        var writer = new RecordingObservationChangeWriter();
        var matcher = new EmptyVariantMatcher();
        var services = OfflineServices.Create(configuration, healthRecorder, writer, matcher);
        services.AddSingleton<IMarketplaceConnector>(connector);
        services.AddConnectorHttpClient(configuration, ConnectorName);
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var job = Assert.Single(scope.ServiceProvider.GetRequiredService<ConnectorPollingJobSource>().CreateJobs());

        var result = await job.RunStepAsync(new JobStepContext(1, Now, Now.AddSeconds(45), Now, null, null), CancellationToken.None);

        Assert.True(result.IsComplete);
        Assert.Equal(Job.DisabledSummary, result.Summary);
        Assert.Equal(0, result.ProcessedCount);
        Assert.Equal(0, result.FailedCount);
        Assert.Equal(0, connector.FetchCallCount);
        Assert.Empty(writer.Batches);
        Assert.Empty(healthRecorder.Outcomes);
        Assert.Equal(0, healthRecorder.ResumeCursorReadCount);
        Assert.Equal(0, matcher.LoadCount);
    }

    private static IConfiguration Configuration(bool enabled)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"Connectors:{ConnectorName}:Enabled"] = enabled ? "true" : "false",
                [$"Connectors:{ConnectorName}:BaseAddress"] = "https://example.test/",
                [$"Connectors:{ConnectorName}:PollingIntervalSeconds"] = "300",
                [$"Connectors:{ConnectorName}:RateLimit:TokenLimit"] = "1",
                [$"Connectors:{ConnectorName}:RateLimit:TokensPerPeriod"] = "1",
                [$"Connectors:{ConnectorName}:RateLimit:PeriodSeconds"] = "60",
            })
            .Build();
    }
}
