using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;

/// <summary>Yu-Gi-Oh! cards. Everything it does is in <see cref="TcgCsvCardConnector"/>.</summary>
public sealed class TcgCsvYuGiOhConnector(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<TcgCsvOptions> tcgCsvOptions,
    Lazy<TcgCsvSnapshot> snapshot,
    TimeProvider timeProvider,
    ILogger<TcgCsvYuGiOhConnector> logger)
    : TcgCsvCardConnector(StaticConnectorName, httpClientFactory, connectorOptions, tcgCsvOptions, snapshot, timeProvider, logger), INamedConnector
{
    public static string StaticConnectorName => "TcgCsvYuGiOh";
}
