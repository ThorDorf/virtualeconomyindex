using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;

/// <summary>Path of Exile, with prices in Chaos Orbs. Everything it does is in <see cref="PathOfExileExchangeConnector"/>.</summary>
public sealed class PathOfExileConnector(
    IPathOfExileExchangeClient client,
    PathOfExileHourStore hourStore,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<PathOfExileOptions> pathOfExileOptions,
    TimeProvider timeProvider,
    ILogger<PathOfExileConnector> logger)
    : PathOfExileExchangeConnector(StaticConnectorName, client, hourStore, connectorOptions, pathOfExileOptions, timeProvider, logger), INamedConnector
{
    public static string StaticConnectorName => "PathOfExile";
}
