using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.RuneScapeWiki;

/// <summary>The RuneScape 3 prices of the RuneScape wiki: the same source and responses, with the addresses of <c>Connectors:RuneScape3Wiki</c>.</summary>
public sealed class RuneScape3WikiConnector(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<RuneScapeWikiOptions> runeScapeWikiOptions,
    TimeProvider timeProvider,
    ILogger<RuneScapeWikiConnector> logger)
    : RuneScapeWikiConnector(httpClientFactory, connectorOptions, runeScapeWikiOptions, timeProvider, logger), INamedConnector
{
    public static new string StaticConnectorName => "RuneScape3Wiki";

    public override string ConnectorName => StaticConnectorName;
}
