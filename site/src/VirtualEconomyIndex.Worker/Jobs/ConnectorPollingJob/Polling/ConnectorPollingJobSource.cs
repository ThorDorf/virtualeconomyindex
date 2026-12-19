using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;

/// <summary>
/// One <see cref="ConnectorPollingJob"/> per registered <see cref="IMarketplaceConnector"/>, named
/// <c>ConnectorPollingJob:&lt;ConnectorName&gt;</c> (architecture sections 2.3 and 4.2). The source is scoped, so every job
/// it creates takes its database context and services from the scope of the step.
/// </summary>
public sealed class ConnectorPollingJobSource(IEnumerable<IMarketplaceConnector> connectors, IServiceProvider serviceProvider)
    : IBackgroundJobSource
{
    public IEnumerable<IBackgroundJob> CreateJobs()
    {
        return connectors
            .Select(connector => (IBackgroundJob)ActivatorUtilities.CreateInstance<ConnectorPollingJob>(serviceProvider, connector))
            .ToList();
    }
}
