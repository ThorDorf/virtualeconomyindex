using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.EveSwaggerInterface;

/// <summary>The trade hub Rens (Rens VI - Moon 8, Heimatar).</summary>
public sealed class EveRensConnector(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<EveSwaggerInterfaceOptions> interfaceOptions,
    TimeProvider timeProvider,
    ILogger<EveRensConnector> logger)
    : EveSwaggerInterfaceConnector(StaticConnectorName, httpClientFactory, connectorOptions, interfaceOptions, timeProvider, logger), INamedConnector
{
    public static string StaticConnectorName => "EveRens";
}
