using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.AlbionOnlineData;

/// <summary>The market of Caerleon, the city between the Royal Cities.</summary>
public sealed class AlbionCaerleonConnector(
    AlbionOnlinePriceSnapshot snapshot,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<AlbionOnlineDataOptions> dataOptions,
    TimeProvider timeProvider,
    ILogger<AlbionCaerleonConnector> logger)
    : AlbionOnlineDataConnector(StaticConnectorName, snapshot, connectorOptions, dataOptions, timeProvider, logger), INamedConnector
{
    public static string StaticConnectorName => "AlbionCaerleon";
}
