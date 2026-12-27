#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>An overlapping variant with its price on both marketplaces.</summary>
/// <param name="ItemName">Item name.</param>
/// <param name="ItemSlug">Item slug.</param>
/// <param name="VariantLabel">Variant label.</param>
/// <param name="FirstPrice">The lowest ask on the first marketplace.</param>
/// <param name="SecondPrice">The lowest ask on the second marketplace.</param>
/// <param name="DifferencePercent">(second − first) ÷ first × 100, 4 decimals.</param>
public sealed record MarketplaceVersusSampleItemReadModel(
    string ItemName,
    string ItemSlug,
    string VariantLabel,
    PriceReadModel FirstPrice,
    PriceReadModel SecondPrice,
    decimal DifferencePercent)
{
    /// <summary>The slug of the game, the first part of the item page address.</summary>
    public string GameSlug { get; init; } = string.Empty;

    /// <summary>The slug of the variant, the last part of its address.</summary>
    public string VariantSlug { get; init; } = string.Empty;

    /// <summary>The catalogue's image key of the item, or null without a picture.</summary>
    public string? ImageSourceUrl { get; init; }
}
