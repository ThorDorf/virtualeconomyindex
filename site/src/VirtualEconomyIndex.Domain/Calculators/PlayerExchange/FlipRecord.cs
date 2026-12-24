namespace VirtualEconomyIndex.Domain.Calculators.PlayerExchange;

/// <summary>
/// What a flip left in each of the last hours, after tax: bought at the average price of those who sold at once, sold at the average price
/// of those who bought at once. The last two single trades say little: their gap is often larger than the profit.
/// </summary>
/// <param name="HourlyProfits">Oldest first; null for an hour in which one of the two sides had no trade.</param>
public sealed record FlipRecord(IReadOnlyList<decimal?> HourlyProfits)
{
    /// <summary>The hours that can be judged.</summary>
    public int PricedHours { get; } = HourlyProfits.Count(profit => profit is not null);

    public int ProfitableHours { get; } = HourlyProfits.Count(profit => profit > 0m);

    /// <summary>The middle of the hourly profits, in whole coins and never rounded up; null without any.</summary>
    public decimal? TypicalProfit { get; } = MiddleOf(HourlyProfits);

    /// <summary>One entry for each hour: the average price of an instant sale and of an instant buy, null without a trade.</summary>
    public static FlipRecord Of(IEnumerable<(decimal? SellPrice, decimal? BuyPrice)> hours, PlayerExchangeTax tax)
    {
        ArgumentNullException.ThrowIfNull(hours);
        ArgumentNullException.ThrowIfNull(tax);
        return new FlipRecord([.. hours.Select(hour => hour is { SellPrice: { } low, BuyPrice: { } high } ? tax.FlipProfit(low, high) : (decimal?)null)]);
    }

    private static decimal? MiddleOf(IEnumerable<decimal?> profits)
    {
        var sorted = profits.OfType<decimal>().Order().ToList();
        return sorted.Count == 0 ? null : Math.Floor((sorted[(sorted.Count - 1) / 2] + sorted[sorted.Count / 2]) / 2m);
    }
}
