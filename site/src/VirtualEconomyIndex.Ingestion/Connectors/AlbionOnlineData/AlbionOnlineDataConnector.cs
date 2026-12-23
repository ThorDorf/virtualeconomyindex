using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.AlbionOnlineData;

/// <summary>
/// Albion Online prices of one city from the Albion Online Data Project (EXP-053): the lowest sell order of each item in normal quality,
/// as a player last saw it, and when that was. An offer nobody has seen for a day is left out. Prices stay in silver. Every city is a
/// connector and a marketplace of its own.
/// </summary>
public abstract partial class AlbionOnlineDataConnector(
    string connectorName,
    AlbionOnlinePriceSnapshot snapshot,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<AlbionOnlineDataOptions> dataOptions,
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

        AlbionOnlineDataOptions options = dataOptions.CurrentValue;
        string city = options.Cities[ConnectorName];
        IReadOnlyList<AlbionOnlinePrice> prices = await snapshot.GetPricesAsync(city, cancellationToken);
        DateTime observedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        DateTime oldestUtc = observedAtUtc.AddHours(-options.MaximumPriceAgeHours);
        List<AlbionOnlinePrice> current = [.. prices.Where(price => price.SellPriceSeenAtUtc >= oldestUtc)];
        if (current.Count == 0)
        {
            // An empty answer would take every item of the city off the site.
            throw new HttpRequestException($"The Albion Online Data Project has no current price in {city}.");
        }

        LogPollParsed(logger, city, current.Count, prices.Count - current.Count);
        foreach (AlbionOnlinePrice price in current)
        {
            yield return new MarketplaceObservation(

                // The prices come without names. Items are matched by identifier; this name only appears in logs.
                MarketHashName: $"Albion Online item {price.ItemIdentifier}",
                ExternalItemIdentifier: price.ItemIdentifier,
                LowestPrice: price.LowestSellPrice,
                CurrencyCode: options.CurrencyCode,
                Quantity: null,
                MedianPrice: null,

                // The two sides are seen at different times. A buy order above the sell order is one that has been filled since.
                HighestBuyOrderPrice: price.BuyPriceSeenAtUtc >= oldestUtc && price.HighestBuyPrice <= price.LowestSellPrice ? price.HighestBuyPrice : null,
                SalesCountLast24Hours: null,
                ListingUrl: null,
                ObservedAtUtc: observedAtUtc,
                NextResumeCursor: null,
                ReportedAtUtc: price.SellPriceSeenAtUtc);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Albion Online poll of {City}: {PriceCount} prices, {OldCount} left out because they are old")]
    private static partial void LogPollParsed(ILogger logger, string city, int priceCount, int oldCount);
}
