using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;

/// <summary>
/// One <see cref="ConnectorPollingJob"/> per registered <see cref="IMarketplaceConnector"/>, named
/// <c>ConnectorPollingJob:&lt;ConnectorName&gt;</c> (architecture sections 2.3 and 4.2), and one more per further game in
/// <c>Connectors:&lt;ConnectorName&gt;:Games</c>, named <c>ConnectorPollingJob:&lt;ConnectorName&gt;:&lt;game slug&gt;</c>. The source is scoped, so every job
/// it creates takes its database context and services from the scope of the step.
/// </summary>
public sealed class ConnectorPollingJobSource(
    IEnumerable<IMarketplaceConnector> connectors,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IServiceProvider serviceProvider)
    : IBackgroundJobSource
{
    public IEnumerable<IBackgroundJob> CreateJobs()
    {
        var jobs = new List<IBackgroundJob>();
        foreach (var connector in connectors)
        {
            jobs.Add(ActivatorUtilities.CreateInstance<ConnectorPollingJob>(serviceProvider, connector));
            jobs.AddRange(connectorOptions.Get(connector.ConnectorName).Games.Keys.Order(StringComparer.Ordinal)
                .Select(gameSlug => ActivatorUtilities.CreateInstance<ConnectorPollingJob>(serviceProvider, connector, gameSlug)));
        }

        return jobs;
    }
}
