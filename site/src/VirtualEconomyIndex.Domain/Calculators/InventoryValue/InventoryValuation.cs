namespace VirtualEconomyIndex.Domain.Calculators.InventoryValue;

/// <summary>The valuation of a list of holdings. Unpriced holdings are excluded from every total.</summary>
/// <param name="TotalValueCents">Sum of the totals of the priced holdings.</param>
/// <param name="ItemCount">Sum of all quantities.</param>
/// <param name="PricedCount">Sum of the quantities that have a reference price.</param>
/// <param name="UnpricedCount">Sum of the quantities that have no reference price.</param>
/// <param name="Holdings">Every holding, by total descending, unpriced last, then by name.</param>
/// <param name="TopHoldings">The first 10 priced holdings.</param>
/// <param name="ValueByCategory">Value per category, by total descending.</param>
/// <param name="Change24HoursRatio">Change of the same holdings over 24 hours as a ratio (0.05 is +5 percent), or null.</param>
/// <param name="Change7DaysRatio">Change of the same holdings over 7 days as a ratio, or null.</param>
public sealed record InventoryValuation(
    long TotalValueCents,
    decimal ItemCount,
    decimal PricedCount,
    decimal UnpricedCount,
    IReadOnlyList<InventoryValuedHolding> Holdings,
    IReadOnlyList<InventoryValuedHolding> TopHoldings,
    IReadOnlyList<InventoryCategoryValue> ValueByCategory,
    decimal? Change24HoursRatio,
    decimal? Change7DaysRatio);
