namespace VirtualEconomyIndex.Domain.Calculators.InventoryValue;

/// <summary>The value of the priced holdings of one category.</summary>
/// <param name="CategoryName">Category name.</param>
/// <param name="TotalCents">Sum of the totals of the priced holdings in the category.</param>
/// <param name="SharePercent">Share of the total inventory value, from 0 to 100, unrounded.</param>
public sealed record InventoryCategoryValue(
    string CategoryName,
    long TotalCents,
    decimal SharePercent);
