using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.Universalis;

/// <summary>The data centre Mana (Japan).</summary>
public sealed class UniversalisManaConnector(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<UniversalisOptions> universalisOptions,
    TimeProvider timeProvider,
    ILogger<UniversalisManaConnector> logger)
    : UniversalisConnector(StaticConnectorName, httpClientFactory, connectorOptions, universalisOptions, timeProvider, logger), INamedConnector
{
    public static string StaticConnectorName => "UniversalisMana";
}
