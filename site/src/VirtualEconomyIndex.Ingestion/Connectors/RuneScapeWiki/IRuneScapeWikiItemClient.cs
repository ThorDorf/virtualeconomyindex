using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.Connectors.RuneScapeWiki;

/// <summary>The item list and the published history of the RuneScape wiki. Each request names the connector of its game; both share the rate limit and the pause of the price connector.</summary>
public interface IRuneScapeWikiItemClient
{
    /// <summary>Every item that is traded on the Grand Exchange, in the order of the source.</summary>
    Task<IReadOnlyList<RuneScapeWikiItem>> GetItemsAsync(string connectorName, CancellationToken cancellationToken);

    /// <summary>The average price and the trades of every item on the newest day the source has finished, which is up to two days ago.</summary>
    Task<RuneScapeWikiDailyTrades> GetDailyTradesAsync(string connectorName, CancellationToken cancellationToken);

    /// <summary>The average price and the trades of every item on one finished day, in a single request.</summary>
    Task<RuneScapeWikiDailyTrades> GetDailyTradesOfDayAsync(string connectorName, DateOnly day, CancellationToken cancellationToken);

    /// <summary>What was traded in the newest five minutes the source has finished, in a single request; null for a game without it.</summary>
    Task<RuneScapeWikiRecentTrades?> GetRecentTradesAsync(string connectorName, CancellationToken cancellationToken);

    /// <summary>The average price of buyers and of sellers for every item in one finished hour, in a single request; empty while the source does not have that hour yet.</summary>
    Task<IReadOnlyDictionary<int, RuneScapeWikiHourPrices>> GetHourPricesAsync(string connectorName, DateTime hourStartUtc, CancellationToken cancellationToken);

    /// <summary>
    /// The published average price of each day of one item, oldest first. The source asks not to loop over items, so a
    /// caller requests each item once and spreads the requests out (<c>docs/expansion/sources/runescape-wiki.md</c>).
    /// </summary>
    Task<IReadOnlyList<SourceDailyPoint>> GetDailySeriesAsync(string connectorName, int itemIdentifier, CancellationToken cancellationToken);

    /// <summary>The guide price of each day of one item, oldest first; empty when none is configured for the game. Requested once per item, like the series above.</summary>
    Task<IReadOnlyList<SourceDailyPoint>> GetGuideSeriesAsync(string connectorName, int itemIdentifier, CancellationToken cancellationToken);

    /// <summary>The guide price and the trades of each day of one item since the exchange opened, for the price history pages; empty when none is configured.</summary>
    Task<IReadOnlyList<SourceDailyPoint>> GetGuideHistoryAsync(string connectorName, int itemIdentifier, CancellationToken cancellationToken);

    /// <summary>The guide prices of now, in one request; an item the source does not know is left out.</summary>
    Task<IReadOnlyDictionary<int, decimal>> GetLatestGuidePricesAsync(string connectorName, IReadOnlyList<int> itemIdentifiers, CancellationToken cancellationToken);
}
