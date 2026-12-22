namespace VirtualEconomyIndex.Domain.Calculators.InventoryValue;

/// <summary>One line of an inventory: an item, how many of it, and its reference prices now and earlier.</summary>
/// <param name="Key">Identifies the holding for the caller; not interpreted.</param>
/// <param name="Name">Item name, used to order holdings of equal value.</param>
/// <param name="CategoryName">Category the value is grouped under.</param>
/// <param name="Quantity">Number held; above 0.</param>
/// <param name="ReferencePriceCents">Reference price now, or null when the item has none.</param>
/// <param name="ReferencePriceCents24HoursAgo">Reference price 24 hours ago, or null when unknown.</param>
/// <param name="ReferencePriceCents7DaysAgo">Reference price 7 days ago, or null when unknown.</param>
public sealed record InventoryHolding(
    string Key,
    string Name,
    string CategoryName,
    decimal Quantity,
    long? ReferencePriceCents,
    long? ReferencePriceCents24HoursAgo,
    long? ReferencePriceCents7DaysAgo);
