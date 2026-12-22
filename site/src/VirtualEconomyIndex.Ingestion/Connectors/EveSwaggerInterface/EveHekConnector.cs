using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.EveSwaggerInterface;

/// <summary>The trade hub Hek (Hek VIII - Moon 12, Metropolis).</summary>
public sealed class EveHekConnector(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<EveSwaggerInterfaceOptions> interfaceOptions,
    TimeProvider timeProvider,
    ILogger<EveHekConnector> logger)
    : EveSwaggerInterfaceConnector(StaticConnectorName, httpClientFactory, connectorOptions, interfaceOptions, timeProvider, logger), INamedConnector
{
    public static string StaticConnectorName => "EveHek";
}
