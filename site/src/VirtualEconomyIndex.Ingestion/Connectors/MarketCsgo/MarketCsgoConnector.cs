using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.MarketCsgo;

/// <summary>
/// Market.CSGO bulk price file (data sources section 2.8): one request per poll, no authentication, one observation
/// per market hash name. The request kill switch is <c>Connectors:MarketCsgo:Enabled</c>. Only the United States
/// dollar file is read.
/// </summary>
public sealed partial class MarketCsgoConnector(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> optionsMonitor,
    TimeProvider timeProvider,
    ILogger<MarketCsgoConnector> logger) : IMarketplaceConnector, INamedConnector
{
    /// <summary>Documented path of the dollar price file, relative to <c>Connectors:MarketCsgo:BaseAddress</c>.</summary>
    private const string PricePath = "api/v2/prices/USD.json";

    public static string StaticConnectorName => "MarketCsgo";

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
        using HttpResponseMessage response = await client
            .GetAsync(new Uri(PricePath, UriKind.Relative), HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        DateTime observedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        await using Stream body = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        MarketCsgoParseResult result = await MarketCsgoResponseParser
            .ParseAsync(body, observedAtUtc, cancellationToken)
            .ConfigureAwait(false);

        LogPollParsed(logger, result.Observations.Count, result.SkippedRowCount);

        foreach (MarketplaceObservation observation in result.Observations)
        {
            yield return observation;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Market.CSGO poll skipped: the connector is switched off")]
    private static partial void LogPollSkippedWhileSwitchedOff(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Market.CSGO poll parsed {ObservationCount} observations and skipped {SkippedRowCount} rows")]
    private static partial void LogPollParsed(ILogger logger, int observationCount, int skippedRowCount);
}
