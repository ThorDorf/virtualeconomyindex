using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;

/// <summary>Path of Exile 2, with prices in Exalted Orbs. Everything it does is in <see cref="PathOfExileExchangeConnector"/>.</summary>
public sealed class PathOfExile2Connector(
    IPathOfExileExchangeClient client,
    PathOfExileHourStore hourStore,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<PathOfExileOptions> pathOfExileOptions,
    TimeProvider timeProvider,
    ILogger<PathOfExile2Connector> logger)
    : PathOfExileExchangeConnector(StaticConnectorName, client, hourStore, connectorOptions, pathOfExileOptions, timeProvider, logger), INamedConnector
{
    public static string StaticConnectorName => "PathOfExile2";
}
