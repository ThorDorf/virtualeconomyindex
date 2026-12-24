namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

/// <summary>What players lately paid for one variant, in the currency of its prices.</summary>
/// <param name="GameSlug">The game, whose rule decides whether it is the price.</param>
/// <param name="Price">The middle price of the sales, above 0.</param>
public sealed record SalePrice(string GameSlug, decimal Price)
{
    private const int PriceDecimals = 4;

    /// <summary>The row with this price when the rule of the game prefers it. A variant that nobody offers stays without a price.</summary>
    public ReferencePriceRow ApplyTo(ReferencePriceRow row, SalePriceRuleOptions rule)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(rule);
        return row.Price is null || row.Price <= Price * rule.OffersCountUpToTimesSales
            ? row
            : row with { Price = Math.Round(Price, PriceDecimals, MidpointRounding.AwayFromZero), IsFromSales = true };
    }

    /// <summary>The middle of the prices; of two middle ones their mean.</summary>
    public static decimal Median(IEnumerable<decimal> prices)
    {
        decimal[] sorted = [.. prices.Order()];
        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2m;
    }
}
