using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.EveSwaggerInterface;

/// <summary>The trade hub Jita (Jita IV - Moon 4, The Forge).</summary>
public sealed class EveJitaConnector(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<EveSwaggerInterfaceOptions> interfaceOptions,
    TimeProvider timeProvider,
    ILogger<EveJitaConnector> logger)
    : EveSwaggerInterfaceConnector(StaticConnectorName, httpClientFactory, connectorOptions, interfaceOptions, timeProvider, logger), INamedConnector
{
    public static string StaticConnectorName => "EveJita";
}
