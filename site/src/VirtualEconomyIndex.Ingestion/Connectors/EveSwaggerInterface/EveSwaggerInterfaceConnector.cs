using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.EveSwaggerInterface;

/// <summary>
/// EVE Online prices of one trade hub from the publisher's own interface (EXP-015): all market orders of the region, page by page,
/// of which those in the station of the hub count. Prices stay in ISK. Every trade hub is a connector and a marketplace of its own.
/// </summary>
public abstract partial class EveSwaggerInterfaceConnector(
    string connectorName,
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<EveSwaggerInterfaceOptions> interfaceOptions,
    TimeProvider timeProvider,
    ILogger logger) : IMarketplaceConnector
{
    private const string PageCountHeader = "X-Pages";
    private const string ErrorsLeftHeader = "X-ESI-Error-Limit-Remain";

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

        EveSwaggerInterfaceOptions options = interfaceOptions.CurrentValue;
        EveTradeHub hub = options.TradeHubs[ConnectorName];
        using HttpClient client = httpClientFactory.CreateClient(ConnectorName);
        ConcurrentBag<IReadOnlyList<EveMarketOrder>> pages = [];
        int pageCount = await ReadPageAsync(client, options, hub.RegionIdentifier, hub.StationIdentifier, 1, pages, cancellationToken);
        await Parallel.ForEachAsync(
            Enumerable.Range(2, Math.Max(0, pageCount - 1)),
            new ParallelOptions { MaxDegreeOfParallelism = options.ParallelRequests, CancellationToken = cancellationToken },
            async (page, token) => await ReadPageAsync(client, options, hub.RegionIdentifier, hub.StationIdentifier, page, pages, token));
        if (options.GlobalMarket.ConnectorName == ConnectorName)
        {
            await ReadGlobalMarketAsync(client, options, pages, cancellationToken);
        }

        Dictionary<int, EveHubMarket> markets = [];
        foreach (EveMarketOrder order in pages.SelectMany(page => page))
        {
            if (!markets.TryGetValue(order.TypeIdentifier, out EveHubMarket? market))
            {
                markets.Add(order.TypeIdentifier, market = new EveHubMarket());
            }

            market.Add(order);
        }

        DateTime observedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        LogPollParsed(logger, ConnectorName, pageCount, markets.Count);
        foreach ((int identifier, EveHubMarket market) in markets.OrderBy(entry => entry.Key))
        {
            string externalIdentifier = identifier.ToString(CultureInfo.InvariantCulture);
            yield return new MarketplaceObservation(

                // The orders have no names. Items are matched by identifier; this name only appears in logs.
                MarketHashName: $"EVE Online item {externalIdentifier}",
                ExternalItemIdentifier: externalIdentifier,
                LowestPrice: market.LowestSellPrice,
                CurrencyCode: options.CurrencyCode,
                Quantity: (int)Math.Min(market.UnitsOnSale, int.MaxValue),
                MedianPrice: null,
                HighestBuyOrderPrice: market.HighestBuyPrice,
                SalesCountLast24Hours: null,
                ListingUrl: null,
                ObservedAtUtc: observedAtUtc,
                NextResumeCursor: null);
        }
    }

    private async Task ReadGlobalMarketAsync(
        HttpClient client, EveSwaggerInterfaceOptions options, ConcurrentBag<IReadOnlyList<EveMarketOrder>> pages, CancellationToken cancellationToken)
    {
        try
        {
            int pageCount = 1;
            for (int page = 1; page <= pageCount; page++)
            {
                pageCount = await ReadPageAsync(client, options, options.GlobalMarket.RegionIdentifier, null, page, pages, cancellationToken);
            }
        }
        catch (HttpRequestException exception)
        {
            // One or two items are not worth losing the poll of the hub.
            LogGlobalMarketFailed(logger, exception);
        }
    }

    /// <summary>Reads one page and keeps the orders of one station, or of all when none is given. Returns the number of pages.</summary>
    private static async Task<int> ReadPageAsync(
        HttpClient client,
        EveSwaggerInterfaceOptions options,
        int regionIdentifier,
        long? stationIdentifier,
        int page,
        ConcurrentBag<IReadOnlyList<EveMarketOrder>> pages,
        CancellationToken cancellationToken)
    {
        string path = string.Format(CultureInfo.InvariantCulture, options.OrdersPath, regionIdentifier, page);
        using HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.Relative), HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (ReadHeader(response, ErrorsLeftHeader) is { } errorsLeft && errorsLeft <= options.MinimumErrorsLeft)
        {
            throw new HttpRequestException(string.Create(CultureInfo.InvariantCulture, $"The source allows only {errorsLeft} more failed requests, so the poll stops."));
        }

        // Orders are filled while the pages are read, so the last page can disappear.
        if (page > 1 && response.StatusCode == HttpStatusCode.NotFound)
        {
            return 0;
        }

        response.EnsureSuccessStatusCode();
        await using Stream body = await response.Content.ReadAsStreamAsync(cancellationToken);
        IReadOnlyList<EveMarketOrder> orders = await EveSwaggerInterfaceResponseParser.ParseOrdersAsync(body, cancellationToken);
        pages.Add([.. orders.Where(order => stationIdentifier is null || order.StationIdentifier == stationIdentifier)]);
        return ReadHeader(response, PageCountHeader) ?? 1;
    }

    private static int? ReadHeader(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out IEnumerable<string>? values)
        && int.TryParse(values.FirstOrDefault(), NumberStyles.None, CultureInfo.InvariantCulture, out int number)
            ? number
            : null;

    [LoggerMessage(Level = LogLevel.Warning, Message = "The market of EVE Online that is open everywhere gave no orders")]
    private static partial void LogGlobalMarketFailed(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "EVE Online poll of {ConnectorName}: {PageCount} pages of orders, {ItemCount} items in the station")]
    private static partial void LogPollParsed(ILogger logger, string connectorName, int pageCount, int itemCount);
}
