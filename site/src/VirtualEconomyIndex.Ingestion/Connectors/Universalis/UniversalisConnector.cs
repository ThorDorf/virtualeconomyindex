using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly.Timeout;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.Universalis;

/// <summary>
/// Final Fantasy XIV prices of one data centre from Universalis (EXP-030): the list of marketable items, then the lowest price and
/// the middle price of the latest sales of each item and quality, many items per request. An item nobody sells is returned without a price. The source is slow at times, so a
/// poll reads a part of the list and the next one goes on behind it, from the start again after the last item. Prices stay in gil. Every data centre is a connector and a marketplace of its own.
/// </summary>
public abstract partial class UniversalisConnector(
    string connectorName,
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<UniversalisOptions> universalisOptions,
    TimeProvider timeProvider,
    ILogger logger) : IMarketplaceConnector
{
    public string ConnectorName { get; } = connectorName;

    public ConnectorCapabilities Capabilities { get; } = new(ReturnsCompleteSnapshot: false, RequiresItemList: false);

    public async IAsyncEnumerable<MarketplaceObservation> FetchAsync(
        ConnectorFetchContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        ConnectorOptions settings = connectorOptions.Get(ConnectorName);
        if (!settings.Enabled)
        {
            yield break;
        }

        UniversalisOptions options = universalisOptions.CurrentValue;
        string dataCentre = options.DataCentres[ConnectorName];
        using HttpClient client = httpClientFactory.CreateClient(ConnectorName);
        List<int> items = [.. await ReadAsync(client, options.MarketableItemsPath, UniversalisResponseParser.ParseMarketableItemsAsync, cancellationToken)];
        items.Sort();

        if (int.TryParse(context.ResumeCursor, NumberStyles.None, CultureInfo.InvariantCulture, out int lastItem))
        {
            items = [.. items.Where(item => item > lastItem), .. items.Where(item => item <= lastItem)];
        }

        int itemCount = Math.Min(items.Count, settings.MaximumItemsPerCycle);
        int askedCount = 0;
        int priceCount = 0;
        int oldCount = 0;
        string? resumeCursor = context.ResumeCursor;
        foreach (int[][] requests in items.Take(settings.MaximumItemsPerCycle).Chunk(options.ItemsPerRequest).Chunk(options.ParallelRequests))
        {
            // One answer takes about two seconds, so several are asked for at once.
            IReadOnlyList<UniversalisPrice>?[] answers = await Task.WhenAll(requests.Select(batch => ReadPricesAsync(client, options, dataCentre, batch, cancellationToken)));
            if (answers.All(answer => answer is null))
            {
                throw new HttpRequestException($"Universalis answered none of {requests.Length} price requests for {dataCentre}.");
            }

            DateTime observedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
            string lastOfRound = requests[^1][^1].ToString(CultureInfo.InvariantCulture);
            bool isLastRound = (askedCount += requests.Sum(batch => batch.Length)) >= itemCount;
            DateTime oldestUploadUtc = observedAtUtc.AddHours(-options.MaximumPriceAgeHours);
            foreach (UniversalisPrice price in answers.SelectMany(answer => answer ?? []))
            {
                bool isOld = price.UploadedAtUtc is { } uploadedAtUtc && uploadedAtUtc < oldestUploadUtc;
                decimal? lowestPrice = isOld || IsNoPrice(price, options) ? null : price.LowestPrice;
                priceCount += lowestPrice is null ? 0 : 1;
                oldCount += isOld ? 1 : 0;
                yield return new MarketplaceObservation(

                    // The prices come without names. Items are matched by identifier; this name only appears in logs.
                    MarketHashName: $"Final Fantasy XIV item {price.Key}",
                    ExternalItemIdentifier: price.Key.ToString(),
                    LowestPrice: lowestPrice,
                    CurrencyCode: options.CurrencyCode,
                    Quantity: null,
                    MedianPrice: price.MedianSalePrice,
                    HighestBuyOrderPrice: null,
                    SalesCountLast24Hours: price.UnitsSoldPerDay is { } units ? (int)Math.Clamp(Math.Round(units), 0m, int.MaxValue) : null,
                    ListingUrl: string.Format(CultureInfo.InvariantCulture, options.ItemUrlTemplate, price.Key.ItemIdentifier),
                    ObservedAtUtc: observedAtUtc,
                    NextResumeCursor: isLastRound ? lastOfRound : resumeCursor);
            }

            resumeCursor = lastOfRound;
        }

        LogPollParsed(logger, dataCentre, itemCount, priceCount, oldCount);
    }

    /// <summary>A high offer that no sale comes near is a joke or a way to show an item, and one far below every sale a mistake.</summary>
    private static bool IsNoPrice(UniversalisPrice price, UniversalisOptions options) =>
        (price.LowestPrice >= options.HighOfferMinimumPrice && !(price.LowestPrice <= options.HighOfferMaximumTimesSalePrice * price.SalePrice))
        || price.LowestPrice * 100 < options.LowOfferMinimumPercentOfSalePrice * price.SalePrice;

    /// <summary>
    /// The prices and latest sales of one group of items, or null. The source now and then fails for the same group again and again; its items keep
    /// their last price, which grows old, and the others are read.
    /// </summary>
    private async Task<IReadOnlyList<UniversalisPrice>?> ReadPricesAsync(
        HttpClient client, UniversalisOptions options, string dataCentre, int[] items, CancellationToken cancellationToken)
    {
        string path = string.Format(CultureInfo.InvariantCulture, options.PricesPath, dataCentre, string.Join(',', items));
        try
        {
            IReadOnlyList<UniversalisPrice> prices = await ReadAsync(client, path, UniversalisResponseParser.ParsePricesAsync, cancellationToken);
            IReadOnlyDictionary<UniversalisItemKey, decimal> sales = await ReadAsync(
                client,
                string.Format(CultureInfo.InvariantCulture, options.LatestSalesPath, dataCentre, string.Join(',', items)),
                (body, token) => UniversalisResponseParser.ParseLatestSalesAsync(body, options.MinimumLatestSales, token),
                cancellationToken);
            return [.. prices.Select(price => price with { MedianSalePrice = sales.TryGetValue(price.Key, out decimal median) ? median : null })];
        }
        catch (Exception exception) when (exception is HttpRequestException or TimeoutRejectedException)
        {
            LogRequestFailed(logger, exception, dataCentre, items[0]);
            return null;
        }
    }

    private static async Task<TResult> ReadAsync<TResult>(
        HttpClient client,
        string path,
        Func<Stream, CancellationToken, Task<TResult>> parse,
        CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.Relative), HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using Stream body = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await parse(body, cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Universalis gave no prices of {DataCentre} for the group that starts with item {ItemIdentifier}")]
    private static partial void LogRequestFailed(ILogger logger, Exception exception, string dataCentre, int itemIdentifier);

    [LoggerMessage(Level = LogLevel.Information, Message = "Universalis poll of {DataCentre}: {ItemCount} items asked, {PriceCount} prices, {OldCount} left out because they are old")]
    private static partial void LogPollParsed(ILogger logger, string dataCentre, int itemCount, int priceCount, int oldCount);
}
