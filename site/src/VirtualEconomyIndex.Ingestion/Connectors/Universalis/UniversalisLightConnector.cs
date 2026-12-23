using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.Universalis;

/// <summary>The data centre Light (Europe).</summary>
public sealed class UniversalisLightConnector(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<UniversalisOptions> universalisOptions,
    TimeProvider timeProvider,
    ILogger<UniversalisLightConnector> logger)
    : UniversalisConnector(StaticConnectorName, httpClientFactory, connectorOptions, universalisOptions, timeProvider, logger), INamedConnector
{
    public static string StaticConnectorName => "UniversalisLight";
}
