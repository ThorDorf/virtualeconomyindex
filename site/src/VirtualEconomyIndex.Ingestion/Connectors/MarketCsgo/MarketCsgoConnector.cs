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

    /// <summary>The HTTP client of the sister sites: its own rate limit and pause, so that a site that blocks us does not stop the main one.</summary>
    internal const string SisterSitesClientName = "MarketCsgoSisterSites";

    public static string StaticConnectorName => "MarketCsgo";

    public string ConnectorName => StaticConnectorName;

    public ConnectorCapabilities Capabilities { get; } = new(ReturnsCompleteSnapshot: true, RequiresItemList: false);

    public async IAsyncEnumerable<MarketplaceObservation> FetchAsync(
        ConnectorFetchContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        ConnectorOptions options = optionsMonitor.Get(ConnectorName);
        if (!options.Enabled)
        {
            LogPollSkippedWhileSwitchedOff(logger);
            yield break;
        }

        // Each other game has a sister site of the same operator with the same price file, for example https://rust.tm/.
        string? gameSite = options.Games.GetValueOrDefault(context.GameSlug)?.BaseAddress;
        Uri priceAddress = string.IsNullOrEmpty(gameSite) ? new Uri(PricePath, UriKind.Relative) : new Uri(new Uri(gameSite), PricePath);
        using HttpClient client = httpClientFactory.CreateClient(string.IsNullOrEmpty(gameSite) ? ConnectorName : SisterSitesClientName);
        using HttpResponseMessage response = await client
            .GetAsync(priceAddress, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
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
            yield return string.IsNullOrEmpty(gameSite) ? observation : observation with { ListingUrl = gameSite };
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Market.CSGO poll skipped: the connector is switched off")]
    private static partial void LogPollSkippedWhileSwitchedOff(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Market.CSGO poll parsed {ObservationCount} observations and skipped {SkippedRowCount} rows")]
    private static partial void LogPollParsed(ILogger logger, int observationCount, int skippedRowCount);
}
