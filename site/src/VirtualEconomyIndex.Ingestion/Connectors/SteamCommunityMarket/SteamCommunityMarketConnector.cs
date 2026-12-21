using System.Globalization;
using System.Net;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.SteamCommunityMarket;

/// <summary>
/// Slow, anonymous reading of the public price overview endpoint, one item per request (data sources section 2.10).
/// The resume cursor is <c>&lt;number of names completed&gt;|&lt;pass start&gt;</c>, or <c>done|&lt;pass start&gt;</c> once
/// a pass has ended. A request never carries a cookie and never uses a Steam account.
/// </summary>
public sealed partial class SteamCommunityMarketConnector(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    TimeProvider timeProvider,
    ILogger<SteamCommunityMarketConnector> logger) : IMarketplaceConnector, INamedConnector
{
    public const string DoneMarker = "done";

    private const char CursorSeparator = '|';

    public static string StaticConnectorName => "SteamCommunityMarket";

    public string ConnectorName => StaticConnectorName;

    public ConnectorCapabilities Capabilities { get; } = new(ReturnsCompleteSnapshot: false, RequiresItemList: true);

    /// <summary>
    /// Yields one observation for every requested name, with null prices when Steam has none, so the resume cursor
    /// always moves on and a name without a price can never hold up a pass.
    /// </summary>
    public async IAsyncEnumerable<MarketplaceObservation> FetchAsync(
        ConnectorFetchContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        ConnectorOptions options = connectorOptions.Get(ConnectorName);
        DateTime now = timeProvider.GetUtcNow().UtcDateTime;

        (int completedCount, DateTime passStartedAtUtc) = ResolvePosition(context.ResumeCursor, now, options.PollingIntervalSeconds, out bool passIsFinished);
        if (passIsFinished)
        {
            LogPassWaiting(passStartedAtUtc, options.PollingIntervalSeconds);
            yield break;
        }

        IReadOnlyList<string> names = context.RequestedMarketHashNames;
        if (completedCount >= names.Count)
        {
            // The list became shorter during the pass; the rest of it is done, so a new pass starts.
            completedCount = 0;
            passStartedAtUtc = now;
        }

        string passStartText = passStartedAtUtc.ToString("O", CultureInfo.InvariantCulture);
        using HttpClient client = httpClientFactory.CreateClient(ConnectorName);

        for (int index = completedCount; index < names.Count; index++)
        {
            string marketHashName = names[index];
            SteamCommunityMarketPrice price = await RequestPriceAsync(client, context.SourceGameKey, marketHashName, cancellationToken).ConfigureAwait(false);
            DateTime observedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
            if (price.IsMalformed)
            {
                LogMalformedResponse(marketHashName);
            }

            int nextIndex = index + 1;
            string position = nextIndex >= names.Count ? DoneMarker : nextIndex.ToString(CultureInfo.InvariantCulture);
            yield return new MarketplaceObservation(
                MarketHashName: marketHashName,
                ExternalItemIdentifier: null,
                LowestPrice: price.LowestPrice,
                CurrencyCode: SteamCommunityMarketResponseParser.CurrencyCode,
                Quantity: null,
                MedianPrice: price.MedianPrice,
                HighestBuyOrderPrice: null,
                SalesCountLast24Hours: price.SalesCountLast24Hours,
                ListingUrl: ListingUrlOf(options.BaseAddress, context.SourceGameKey, marketHashName),
                ObservedAtUtc: observedAtUtc,
                NextResumeCursor: string.Concat(position, CursorSeparator, passStartText));
        }
    }

    private static async Task<SteamCommunityMarketPrice> RequestPriceAsync(HttpClient client, string appIdentifier, string marketHashName, CancellationToken cancellationToken)
    {
        string path = string.Create(
            CultureInfo.InvariantCulture,
            $"market/priceoverview/?appid={Uri.EscapeDataString(appIdentifier)}&currency=1&market_hash_name={Uri.EscapeDataString(marketHashName)}");

        // HTTP 429 and 403 surface here as ConnectorPausedException from the shared pause handler; the cursor of the
        // observations already yielded keeps the position, so the next run resumes from it.
        using HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.Relative), cancellationToken).ConfigureAwait(false);
        string body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.InternalServerError && SteamCommunityMarketResponseParser.Parse(body) == SteamCommunityMarketPrice.None)
        {
            // Steam is reported to answer an unknown name with status 500 and {"success":false}: an answer, not an outage.
            return SteamCommunityMarketPrice.None;
        }

        response.EnsureSuccessStatusCode();
        return SteamCommunityMarketResponseParser.Parse(body);
    }

    private static string ListingUrlOf(string baseAddress, string appIdentifier, string marketHashName) =>
        $"{baseAddress.TrimEnd('/')}/market/listings/{Uri.EscapeDataString(appIdentifier)}/{Uri.EscapeDataString(marketHashName)}";

    private static (int CompletedCount, DateTime PassStartedAtUtc) ResolvePosition(string? cursor, DateTime now, int passIntervalSeconds, out bool passIsFinished)
    {
        passIsFinished = false;
        if (cursor is not null && cursor.Split(CursorSeparator) is [string positionText, string startText]
            && DateTime.TryParse(startText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime passStart))
        {
            if (positionText == DoneMarker)
            {
                if (now - passStart < TimeSpan.FromSeconds(passIntervalSeconds))
                {
                    passIsFinished = true;
                    return (0, passStart);
                }
            }
            else if (int.TryParse(positionText, NumberStyles.None, CultureInfo.InvariantCulture, out int completedCount))
            {
                return (completedCount, passStart);
            }
        }

        return (0, now);
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Steam pass started at {PassStartedAtUtc:O} is younger than {PassIntervalSeconds} seconds; nothing requested.")]
    private partial void LogPassWaiting(DateTime passStartedAtUtc, int passIntervalSeconds);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The Steam price overview of {MarketHashName} could not be read as United States dollars; no price is recorded.")]
    private partial void LogMalformedResponse(string marketHashName);
}
