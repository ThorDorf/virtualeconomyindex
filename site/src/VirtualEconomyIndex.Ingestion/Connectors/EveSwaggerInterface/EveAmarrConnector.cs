using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.EveSwaggerInterface;

/// <summary>The trade hub Amarr (Amarr VIII, Domain).</summary>
public sealed class EveAmarrConnector(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<EveSwaggerInterfaceOptions> interfaceOptions,
    TimeProvider timeProvider,
    ILogger<EveAmarrConnector> logger)
    : EveSwaggerInterfaceConnector(StaticConnectorName, httpClientFactory, connectorOptions, interfaceOptions, timeProvider, logger), INamedConnector
{
    public static string StaticConnectorName => "EveAmarr";
}
