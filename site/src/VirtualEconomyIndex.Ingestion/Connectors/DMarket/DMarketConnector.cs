using System.Globalization;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.DMarket;

/// <summary>
/// The best offer and the best order of every title through signed requests, one batch of titles per request (data sources
/// section 2.5). A pass takes several steps: the resume cursor is <c>&lt;number of titles completed&gt;|&lt;pass start&gt;</c>, or
/// <c>done|&lt;pass start&gt;</c> once a pass has ended.
/// </summary>
public sealed partial class DMarketConnector(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<DMarketOptions> dmarketOptions,
    TimeProvider timeProvider,
    ILogger<DMarketConnector> logger) : IMarketplaceConnector, INamedConnector
{
    public const string DoneMarker = "done";

    public const string MissingCredentialsMessage = "DMarket credentials are not configured";

    private const char CursorSeparator = '|';

    private const string AggregatedPricesPath = "marketplace-api/v1/aggregated-prices";

    public static string StaticConnectorName => "DMarket";

    public string ConnectorName => StaticConnectorName;

    public ConnectorCapabilities Capabilities { get; } = new(ReturnsCompleteSnapshot: false, RequiresItemList: true);

    public async IAsyncEnumerable<MarketplaceObservation> FetchAsync(
        ConnectorFetchContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        ConnectorOptions options = connectorOptions.Get(ConnectorName);
        if (string.IsNullOrWhiteSpace(options.ApiKey) || string.IsNullOrWhiteSpace(options.ApiSecret))
        {
            throw new InvalidOperationException(MissingCredentialsMessage);
        }

        DMarketOptions settings = dmarketOptions.CurrentValue;
        DateTime now = timeProvider.GetUtcNow().UtcDateTime;
        if (ResolvePosition(context.ResumeCursor, now, options.PollingIntervalSeconds) is not var (completedCount, passStartedAtUtc))
        {
            yield break;
        }

        // The job orders the names by value, which changes during a pass; the cursor needs an order that does not.
        List<string> titles = [.. context.RequestedMarketHashNames.Order(StringComparer.Ordinal)];
        if (completedCount >= titles.Count)
        {
            completedCount = 0;
            passStartedAtUtc = now;
        }

        string passStartText = passStartedAtUtc.ToString("O", CultureInfo.InvariantCulture);
        using HttpClient client = httpClientFactory.CreateClient(ConnectorName);
        for (int batchCount = 0; batchCount < settings.MaximumBatchesPerStep && completedCount < titles.Count; batchCount++)
        {
            List<string> batch = titles.GetRange(completedCount, Math.Min(settings.BatchSize, titles.Count - completedCount));
            (IReadOnlyList<DMarketPrice> prices, int skippedRowCount) = await RequestAsync(client, settings, batch, cancellationToken).ConfigureAwait(false);
            DateTime observedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
            LogBatch(batch.Count, prices.Count, skippedRowCount);

            completedCount += batch.Count;
            string position = completedCount >= titles.Count ? DoneMarker : completedCount.ToString(CultureInfo.InvariantCulture);
            string resumeCursor = string.Concat(position, CursorSeparator, passStartText);
            if (prices.Count == 0)
            {
                // The polling job keeps the cursor of an observation without a name and drops the rest, so the pass moves on.
                yield return PositionOnly(resumeCursor, observedAtUtc);
            }

            for (int index = 0; index < prices.Count; index++)
            {
                yield return ToObservation(prices[index], settings, observedAtUtc, index == prices.Count - 1 ? resumeCursor : null);
            }
        }
    }

    private static async Task<(IReadOnlyList<DMarketPrice> Prices, int SkippedRowCount)> RequestAsync(
        HttpClient client,
        DMarketOptions settings,
        List<string> titles,
        CancellationToken cancellationToken)
    {
        // The limit is the number of titles, so the answer is always one page and its nextCursor is not needed.
        DMarketPriceRequest body = new(new DMarketPriceFilter(settings.GameIdentifier, titles), titles.Count.ToString(CultureInfo.InvariantCulture));
        using HttpResponseMessage response = await client
            .PostAsJsonAsync(new Uri(AggregatedPricesPath, UriKind.Relative), body, cancellationToken)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        await using Stream content = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        return await DMarketResponseParser.ParseAsync(content, settings.PriceDivisor, cancellationToken).ConfigureAwait(false);
    }

    private static MarketplaceObservation ToObservation(DMarketPrice price, DMarketOptions settings, DateTime observedAtUtc, string? resumeCursor) => new(
        MarketHashName: price.Title,
        ExternalItemIdentifier: null,
        LowestPrice: price.LowestPrice,
        CurrencyCode: price.CurrencyCode,
        Quantity: price.OfferCount,
        MedianPrice: null,
        HighestBuyOrderPrice: price.HighestBuyOrderPrice,
        SalesCountLast24Hours: null,
        ListingUrl: settings.ListingUrlTemplate.Replace("{title}", Uri.EscapeDataString(price.Title), StringComparison.Ordinal),
        ObservedAtUtc: observedAtUtc,
        NextResumeCursor: resumeCursor);

    private static MarketplaceObservation PositionOnly(string resumeCursor, DateTime observedAtUtc) => new(
        MarketHashName: string.Empty,
        ExternalItemIdentifier: null,
        LowestPrice: null,
        CurrencyCode: DMarketResponseParser.DollarCode,
        Quantity: null,
        MedianPrice: null,
        HighestBuyOrderPrice: null,
        SalesCountLast24Hours: null,
        ListingUrl: null,
        ObservedAtUtc: observedAtUtc,
        NextResumeCursor: resumeCursor);

    /// <summary>Where the pass goes on; null while a finished pass is younger than the polling interval.</summary>
    private static (int CompletedCount, DateTime PassStartedAtUtc)? ResolvePosition(string? cursor, DateTime now, int passIntervalSeconds)
    {
        if (cursor?.Split(CursorSeparator) is not [string positionText, string startText]
            || !DateTime.TryParse(startText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime passStart))
        {
            return (0, now);
        }

        if (positionText == DoneMarker)
        {
            return now - passStart < TimeSpan.FromSeconds(passIntervalSeconds) ? null : (0, now);
        }

        return int.TryParse(positionText, NumberStyles.None, CultureInfo.InvariantCulture, out int completedCount) ? (completedCount, passStart) : (0, now);
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "DMarket: {TitleCount} titles asked, {PriceCount} answered, {SkippedRowCount} malformed rows skipped.")]
    private partial void LogBatch(int titleCount, int priceCount, int skippedRowCount);
}
