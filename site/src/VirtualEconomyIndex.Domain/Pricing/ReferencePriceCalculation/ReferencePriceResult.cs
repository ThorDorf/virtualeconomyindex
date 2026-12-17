namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>The neutral price of a variant and the figures of the asks it was calculated from.</summary>
/// <param name="Price">Median of the remaining asks, rounded to 2 decimals; <c>null</c> when too few remain.</param>
/// <param name="LowestPrice">Cheapest remaining ask; <c>null</c> when there is no price.</param>
/// <param name="HighestPrice">Dearest remaining ask; <c>null</c> when there is no price.</param>
/// <param name="LowestMarketplaceIdentifier">Marketplace of the cheapest remaining ask; <c>null</c> when there is no price.</param>
/// <param name="MarketplaceCount">Number of remaining asks; 0 when there is no price.</param>
/// <param name="TotalQuantity">Sum of the quantities of the remaining asks; 0 when there is no price.</param>
/// <param name="ListedValue">Sum of price × quantity of the remaining asks, rounded to 4 decimals; 0 when there is no price.</param>
/// <param name="IsLowConfidence">True when the price rests on 1 or 2 asks.</param>
/// <param name="ExcludedMarketplaceIdentifiers">Eligible asks removed by the outlier rule, in ascending identifier order.</param>
public sealed record ReferencePriceResult(
    decimal? Price,
    decimal? LowestPrice,
    decimal? HighestPrice,
    short? LowestMarketplaceIdentifier,
    int MarketplaceCount,
    int TotalQuantity,
    decimal ListedValue,
    bool IsLowConfidence,
    IReadOnlyList<short> ExcludedMarketplaceIdentifiers);
