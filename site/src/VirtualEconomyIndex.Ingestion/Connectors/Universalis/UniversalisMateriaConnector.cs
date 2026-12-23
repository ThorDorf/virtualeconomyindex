using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.Universalis;

/// <summary>The data centre Materia (Oceania).</summary>
public sealed class UniversalisMateriaConnector(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<UniversalisOptions> universalisOptions,
    TimeProvider timeProvider,
    ILogger<UniversalisMateriaConnector> logger)
    : UniversalisConnector(StaticConnectorName, httpClientFactory, connectorOptions, universalisOptions, timeProvider, logger), INamedConnector
{
    public static string StaticConnectorName => "UniversalisMateria";
}
