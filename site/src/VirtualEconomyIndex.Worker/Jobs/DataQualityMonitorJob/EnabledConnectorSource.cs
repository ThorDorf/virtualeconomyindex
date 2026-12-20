using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob;

internal sealed class EnabledConnectorSource(IEnumerable<IMarketplaceConnector> connectors, IOptionsMonitor<ConnectorOptions> connectorOptions)
    : IEnabledConnectorSource
{
    public IReadOnlyList<EnabledConnector> GetEnabledConnectors()
    {
        return
        [
            .. connectors
                .Select(connector => (connector.ConnectorName, Options: connectorOptions.Get(connector.ConnectorName)))
                .Where(pair => pair.Options.Enabled)
                .Select(pair => new EnabledConnector(pair.ConnectorName, pair.Options.PollingIntervalSeconds))
                .OrderBy(connector => connector.ConnectorName, StringComparer.Ordinal),
        ];
    }
}
