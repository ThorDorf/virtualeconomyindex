namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>
/// All the current asks of one variant plus its price walk: the single source of every price the part writes for the
/// variant (summaries, rollups, reference prices, indexes), so the tables agree with each other.
/// </summary>
internal sealed class SampleVariantMarket
{
    public SampleVariantMarket(int variantIdentifier, int itemIdentifier, IReadOnlyList<SampleMarketplaceAsk> asks, SamplePriceWalk walk)
    {
        VariantIdentifier = variantIdentifier;
        ItemIdentifier = itemIdentifier;
        Asks = asks;
        Walk = walk;
    }

    public int VariantIdentifier { get; }

    public int ItemIdentifier { get; }

    public IReadOnlyList<SampleMarketplaceAsk> Asks { get; }

    public SamplePriceWalk Walk { get; }

    public int TotalQuantity => Asks.Sum(ask => ask.Quantity);

    /// <summary>The price of one series at a moment: its current ask times the walk, in whole cents, at least 0.01.</summary>
    public decimal PriceAt(SampleMarketplaceAsk ask, DateTime time)
    {
        ArgumentNullException.ThrowIfNull(ask);
        return Math.Max(0.01m, Math.Round(ask.Price * Walk.MultiplierAt(time), 2, MidpointRounding.AwayFromZero));
    }

    /// <summary>The median of the asks at a moment, rounded like <c>ReferencePriceCalculator</c> (no ask is an outlier in the sample).</summary>
    public decimal ReferencePriceAt(DateTime time)
    {
        var prices = Asks.Select(ask => PriceAt(ask, time)).Order().ToArray();
        var middle = prices.Length / 2;
        var median = prices.Length % 2 == 1 ? prices[middle] : (prices[middle - 1] + prices[middle]) / 2m;
        return Math.Round(median, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>The sum of ask times quantity at a moment (quantities do not change over the sample history).</summary>
    public decimal ListedValueAt(DateTime time) =>
        Math.Round(Asks.Sum(ask => PriceAt(ask, time) * ask.Quantity), 4, MidpointRounding.AwayFromZero);
}
