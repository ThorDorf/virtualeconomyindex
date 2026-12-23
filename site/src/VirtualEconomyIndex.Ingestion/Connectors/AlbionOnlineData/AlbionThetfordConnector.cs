using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.AlbionOnlineData;

/// <summary>The market of Thetford, the Royal City in the swamp.</summary>
public sealed class AlbionThetfordConnector(
    AlbionOnlinePriceSnapshot snapshot,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<AlbionOnlineDataOptions> dataOptions,
    TimeProvider timeProvider,
    ILogger<AlbionThetfordConnector> logger)
    : AlbionOnlineDataConnector(StaticConnectorName, snapshot, connectorOptions, dataOptions, timeProvider, logger), INamedConnector
{
    public static string StaticConnectorName => "AlbionThetford";
}
