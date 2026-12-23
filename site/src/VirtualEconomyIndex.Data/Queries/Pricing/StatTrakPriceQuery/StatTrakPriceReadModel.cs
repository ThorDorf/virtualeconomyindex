#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <param name="ItemName">The item.</param>
/// <param name="VariantLabel">The exterior the two prices are for, such as "Field-Tested".</param>
/// <param name="ItemPagePath">The item page, or null while that page is hidden.</param>
/// <param name="NormalPrice">The reference price without StatTrak, in United States dollars.</param>
/// <param name="StatTrakPrice">The reference price with StatTrak, in United States dollars.</param>
/// <param name="CalculatedAtUtc">When the older of the two prices was calculated.</param>
public sealed record StatTrakPriceReadModel(
    string ItemName,
    string VariantLabel,
    string? ItemPagePath,
    decimal NormalPrice,
    decimal StatTrakPrice,
    DateTime CalculatedAtUtc)
{
    /// <summary>What StatTrak adds to the price, in percent; below zero when it is the cheaper one.</summary>
    public decimal PremiumPercent => ((StatTrakPrice / NormalPrice) - 1m) * 100m;
}
