namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>The spread between the lowest ask and the highest bid (product specification section 4).</summary>
/// <param name="Amount">Lowest ask minus highest bid, in dollars, rounded to 4 decimals. Negative when the market is crossed.</param>
/// <param name="Percent">Amount divided by the lowest ask, times 100, rounded to 4 decimals.</param>
/// <param name="IsCrossedMarket">True when the highest bid is above the lowest ask; the value is kept as it is.</param>
public sealed record SpreadResult(decimal Amount, decimal Percent, bool IsCrossedMarket);
