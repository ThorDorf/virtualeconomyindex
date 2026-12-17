namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>Highest bid and spread between the lowest ask and the highest bid (product specification section 4).</summary>
public static class SpreadCalculator
{
    /// <summary>The maximum buy-order price above 0, or <c>null</c> when there is none.</summary>
    public static decimal? HighestBid(IEnumerable<decimal?> buyOrderPrices)
    {
        ArgumentNullException.ThrowIfNull(buyOrderPrices);

        decimal? highest = null;
        foreach (decimal? buyOrderPrice in buyOrderPrices)
        {
            if (buyOrderPrice is > 0m && (highest is null || buyOrderPrice > highest))
            {
                highest = buyOrderPrice;
            }
        }

        return highest;
    }

    /// <summary>
    /// The spread, or <c>null</c> when there is no bid or the lowest ask is not above 0.
    /// The amount is the ask minus the bid; the percent is the amount divided by the ask.
    /// </summary>
    public static SpreadResult? Calculate(decimal? lowestAsk, decimal? highestBid)
    {
        if (lowestAsk is not > 0m || highestBid is null)
        {
            return null;
        }

        decimal ask = lowestAsk.Value;
        decimal amount = Math.Round(ask - highestBid.Value, 4, MidpointRounding.AwayFromZero);
        decimal percent = Math.Round(amount / ask * 100m, 4, MidpointRounding.AwayFromZero);

        return new SpreadResult(amount, percent, amount < 0m);
    }
}
