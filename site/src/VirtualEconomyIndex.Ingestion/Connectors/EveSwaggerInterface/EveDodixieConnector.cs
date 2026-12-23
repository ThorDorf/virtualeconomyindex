using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.EveSwaggerInterface;

/// <summary>The trade hub Dodixie (Dodixie IX - Moon 20, Sinq Laison).</summary>
public sealed class EveDodixieConnector(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<EveSwaggerInterfaceOptions> interfaceOptions,
    TimeProvider timeProvider,
    ILogger<EveDodixieConnector> logger)
    : EveSwaggerInterfaceConnector(StaticConnectorName, httpClientFactory, connectorOptions, interfaceOptions, timeProvider, logger), INamedConnector
{
    public static string StaticConnectorName => "EveDodixie";
}
