namespace VirtualEconomyIndex.Ingestion.Connectors.Skinport;

/// <summary>
/// The prices of versions that share one market name, from the last poll. The catalogue has one variant per market name (decision DATA-8),
/// so they are in no table; they are kept in memory until the next poll.
/// </summary>
public sealed class SkinportVersionPrices
{
    private volatile IReadOnlyDictionary<(string MarketHashName, string Version), decimal>? counterStrike;

    /// <summary>Steam's number of Counter-Strike 2, the only game with such versions.</summary>
    private const string CounterStrikeKey = "730";

    /// <summary>The prices in United States dollars; null until the first poll since the start.</summary>
    public IReadOnlyDictionary<(string MarketHashName, string Version), decimal>? CounterStrike => counterStrike;

    public void Set(string sourceGameKey, IReadOnlyDictionary<(string MarketHashName, string Version), decimal> prices)
    {
        ArgumentNullException.ThrowIfNull(prices);
        if (sourceGameKey == CounterStrikeKey && prices.Count > 0)
        {
            counterStrike = prices;
        }
    }
}
