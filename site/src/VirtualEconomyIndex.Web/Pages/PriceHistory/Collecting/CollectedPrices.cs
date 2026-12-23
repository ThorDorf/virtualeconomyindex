namespace VirtualEconomyIndex.Web.Pages.PriceHistory.Collecting;

/// <summary>The kept prices of one item, one per week from <paramref name="FirstWeek"/> on.</summary>
/// <param name="FirstWeek">The number of the first week (<see cref="PriceWeek"/>).</param>
/// <param name="Prices">The guide price on the last day of each week; that of the current week changes until it ends.</param>
/// <param name="DailyTrades">The average number traded on a day of each week; 0 when unknown.</param>
/// <param name="CollectedOn">When the whole history was requested.</param>
public sealed record CollectedPrices(int FirstWeek, IReadOnlyList<decimal> Prices, IReadOnlyList<long> DailyTrades, DateOnly CollectedOn)
{
    public int LastWeek => FirstWeek + Prices.Count - 1;

    /// <summary>The same prices with the one of now in <paramref name="week"/>. Weeks without a price keep the one before.</summary>
    public CollectedPrices WithLatest(int week, decimal price)
    {
        if (Prices.Count == 0 || week < LastWeek)
        {
            return this;
        }

        var prices = Prices.Take(week - FirstWeek).ToList();
        var trades = DailyTrades.ToList();
        while (prices.Count < week - FirstWeek)
        {
            prices.Add(prices[^1]);
        }

        prices.Add(price);
        while (trades.Count < prices.Count)
        {
            trades.Add(0);
        }

        return this with { Prices = prices, DailyTrades = trades };
    }
}
