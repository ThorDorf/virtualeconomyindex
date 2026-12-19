using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling.ConnectorPollingJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Polling;

/// <summary><see cref="ConnectorPollingJobSource"/>: one job per registered connector.</summary>
public sealed class ConnectorPollingJobSourceTests
{
    [Fact]
    public async Task Two_registered_connectors_give_two_jobs_with_distinct_names()
    {
        var configuration = new ConfigurationBuilder().Build();
        var services = OfflineServices.Create(configuration, new RecordingHealthRecorder(), new RecordingObservationChangeWriter(), new EmptyVariantMatcher());
        var capabilities = new ConnectorCapabilities(ReturnsCompleteSnapshot: true, RequiresItemList: false);
        services.AddSingleton<IMarketplaceConnector>(new ScriptedConnector("FirstConnector", capabilities));
        services.AddSingleton<IMarketplaceConnector>(new ScriptedConnector("SecondConnector", capabilities));
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var jobs = scope.ServiceProvider.GetServices<IBackgroundJobSource>().SelectMany(source => source.CreateJobs()).ToList();

        Assert.Equal(
            ["ConnectorPollingJob:FirstConnector", "ConnectorPollingJob:SecondConnector"],
            jobs.Select(job => job.Name).Order(StringComparer.Ordinal).ToArray());
        Assert.All(jobs, job => Assert.IsType<Job>(job));
    }

    [Fact]
    public async Task No_registered_connector_gives_no_job()
    {
        var configuration = new ConfigurationBuilder().Build();
        var services = OfflineServices.Create(configuration, new RecordingHealthRecorder(), new RecordingObservationChangeWriter(), new EmptyVariantMatcher());
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        Assert.Empty(scope.ServiceProvider.GetRequiredService<ConnectorPollingJobSource>().CreateJobs());
    }

    [Fact]
    public void The_source_is_registered_once_however_often_the_extension_is_called()
    {
        var configuration = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();

        services.AddConnectorPollingJob(configuration);
        services.AddConnectorPollingJob(configuration);

        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IBackgroundJobSource));
    }
}
