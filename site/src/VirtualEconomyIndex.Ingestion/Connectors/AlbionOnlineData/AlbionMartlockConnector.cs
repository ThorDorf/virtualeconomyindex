using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.AlbionOnlineData;

/// <summary>The market of Martlock, the Royal City in the highlands.</summary>
public sealed class AlbionMartlockConnector(
    AlbionOnlinePriceSnapshot snapshot,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<AlbionOnlineDataOptions> dataOptions,
    TimeProvider timeProvider,
    ILogger<AlbionMartlockConnector> logger)
    : AlbionOnlineDataConnector(StaticConnectorName, snapshot, connectorOptions, dataOptions, timeProvider, logger), INamedConnector
{
    public static string StaticConnectorName => "AlbionMartlock";
}
