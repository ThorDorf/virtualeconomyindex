using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.Universalis;

/// <summary>
/// Final Fantasy XIV prices of one data centre from Universalis (EXP-030): the list of marketable items, then the lowest price of
/// each item and quality, 100 items per request. Prices stay in gil. Every data centre is a connector and a marketplace of its own.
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

    public ConnectorCapabilities Capabilities { get; } = new(ReturnsCompleteSnapshot: true, RequiresItemList: false);

    public async IAsyncEnumerable<MarketplaceObservation> FetchAsync(
        ConnectorFetchContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!connectorOptions.Get(ConnectorName).Enabled)
        {
            yield break;
        }

        UniversalisOptions options = universalisOptions.CurrentValue;
        string dataCentre = options.DataCentres[ConnectorName];
        using HttpClient client = httpClientFactory.CreateClient(ConnectorName);
        IReadOnlyList<int> items = await ReadAsync(client, options.MarketableItemsPath, UniversalisResponseParser.ParseMarketableItemsAsync, cancellationToken);

        int priceCount = 0;
        int oldCount = 0;
        foreach (int[][] requests in items.Chunk(options.ItemsPerRequest).Chunk(options.ParallelRequests))
        {
            // One answer takes about two seconds, so several are asked for at once.
            IReadOnlyList<UniversalisPrice>[] answers = await Task.WhenAll(requests.Select(batch => ReadAsync(
                client,
                string.Format(CultureInfo.InvariantCulture, options.PricesPath, dataCentre, string.Join(',', batch)),
                UniversalisResponseParser.ParsePricesAsync,
                cancellationToken)));
            DateTime observedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
            DateTime oldestUploadUtc = observedAtUtc.AddHours(-options.MaximumPriceAgeHours);
            foreach (UniversalisPrice price in answers.SelectMany(prices => prices))
            {
                if (price.UploadedAtUtc is { } uploadedAtUtc && uploadedAtUtc < oldestUploadUtc)
                {
                    oldCount++;
                    continue;
                }

                priceCount++;
                yield return new MarketplaceObservation(

                    // The prices come without names. Items are matched by identifier; this name only appears in logs.
                    MarketHashName: $"Final Fantasy XIV item {price.Key}",
                    ExternalItemIdentifier: price.Key.ToString(),
                    LowestPrice: price.LowestPrice,
                    CurrencyCode: options.CurrencyCode,
                    Quantity: null,
                    MedianPrice: null,
                    HighestBuyOrderPrice: null,
                    SalesCountLast24Hours: price.UnitsSoldPerDay is { } units ? (int)Math.Clamp(Math.Round(units), 0m, int.MaxValue) : null,
                    ListingUrl: string.Format(CultureInfo.InvariantCulture, options.ItemUrlTemplate, price.Key.ItemIdentifier),
                    ObservedAtUtc: observedAtUtc,
                    NextResumeCursor: null);
            }
        }

        LogPollParsed(logger, dataCentre, items.Count, priceCount, oldCount);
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

    [LoggerMessage(Level = LogLevel.Information, Message = "Universalis poll of {DataCentre}: {ItemCount} items asked, {PriceCount} prices, {OldCount} left out because they are old")]
    private static partial void LogPollParsed(ILogger logger, string dataCentre, int itemCount, int priceCount, int oldCount);
}
