using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.AlbionOnlineData;

/// <summary>The market of Lymhurst, the Royal City in the forest.</summary>
public sealed class AlbionLymhurstConnector(
    AlbionOnlinePriceSnapshot snapshot,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<AlbionOnlineDataOptions> dataOptions,
    TimeProvider timeProvider,
    ILogger<AlbionLymhurstConnector> logger)
    : AlbionOnlineDataConnector(StaticConnectorName, snapshot, connectorOptions, dataOptions, timeProvider, logger), INamedConnector
{
    public static string StaticConnectorName => "AlbionLymhurst";
}
