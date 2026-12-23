using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.Universalis;

/// <summary>The data centre Aether (North America).</summary>
public sealed class UniversalisAetherConnector(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<UniversalisOptions> universalisOptions,
    TimeProvider timeProvider,
    ILogger<UniversalisAetherConnector> logger)
    : UniversalisConnector(StaticConnectorName, httpClientFactory, connectorOptions, universalisOptions, timeProvider, logger), INamedConnector
{
    public static string StaticConnectorName => "UniversalisAether";
}
