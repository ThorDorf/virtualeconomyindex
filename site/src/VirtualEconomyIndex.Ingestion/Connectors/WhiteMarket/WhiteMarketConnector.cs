using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.WhiteMarket;

/// <summary>
/// White.market public price export (data sources section 2.9): one request per poll, no authentication, one
/// observation per market hash name. The request kill switch is <c>Connectors:WhiteMarket:Enabled</c>.
/// </summary>
public sealed partial class WhiteMarketConnector(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> optionsMonitor,
    TimeProvider timeProvider,
    ILogger<WhiteMarketConnector> logger) : IMarketplaceConnector, INamedConnector
{
    public static string StaticConnectorName => "WhiteMarket";

    public string ConnectorName => StaticConnectorName;

    public ConnectorCapabilities Capabilities { get; } = new(ReturnsCompleteSnapshot: true, RequiresItemList: false);

    public async IAsyncEnumerable<MarketplaceObservation> FetchAsync(
        ConnectorFetchContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!optionsMonitor.Get(ConnectorName).Enabled)
        {
            LogPollSkippedWhileSwitchedOff(logger);
            yield break;
        }

        using HttpClient client = httpClientFactory.CreateClient(ConnectorName);
        string path = $"export/v1/prices/{Uri.EscapeDataString(context.SourceGameKey)}.json";
        using HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.Relative), cancellationToken);
        response.EnsureSuccessStatusCode();

        DateTime observedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        await using Stream body = await response.Content.ReadAsStreamAsync(cancellationToken);
        WhiteMarketParseResult result = await WhiteMarketResponseParser.ParseAsync(body, observedAtUtc, cancellationToken);

        LogPollParsed(logger, result.Observations.Count, result.SkippedRowCount);

        foreach (MarketplaceObservation observation in result.Observations)
        {
            yield return observation;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "White.market poll skipped: the connector is switched off")]
    private static partial void LogPollSkippedWhileSwitchedOff(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "White.market poll parsed {ObservationCount} observations and skipped {SkippedRowCount} rows")]
    private static partial void LogPollParsed(ILogger logger, int observationCount, int skippedRowCount);
}
