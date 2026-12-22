namespace VirtualEconomyIndex.Domain.Calculators.InventoryValue;

/// <summary>A holding with its value at the reference price.</summary>
/// <param name="Holding">The holding that was valued.</param>
/// <param name="TotalCents">Quantity times reference price, rounded half up; null when the holding has no reference price.</param>
/// <param name="SevenDayChangeRatio">Price now divided by the price 7 days ago, minus 1; null when either price is missing or the earlier price is 0.</param>
public sealed record InventoryValuedHolding(
    InventoryHolding Holding,
    long? TotalCents,
    decimal? SevenDayChangeRatio);
