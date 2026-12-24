using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.AlbionOnlineData;

/// <summary>The market of Bridgewatch, the Royal City in the steppe.</summary>
public sealed class AlbionBridgewatchConnector(
    AlbionOnlinePriceSnapshot snapshot,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<AlbionOnlineDataOptions> dataOptions,
    TimeProvider timeProvider,
    ILogger<AlbionBridgewatchConnector> logger)
    : AlbionOnlineDataConnector(StaticConnectorName, snapshot, connectorOptions, dataOptions, timeProvider, logger), INamedConnector
{
    public static string StaticConnectorName => "AlbionBridgewatch";
}
