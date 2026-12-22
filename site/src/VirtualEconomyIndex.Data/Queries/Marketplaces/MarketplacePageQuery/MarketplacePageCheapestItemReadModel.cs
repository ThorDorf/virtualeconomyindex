#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>A variant where the marketplace has the lowest ask. The saving is against the second-lowest price.</summary>
/// <param name="ItemName">Item name.</param>
/// <param name="ItemSlug">Item slug.</param>
/// <param name="VariantLabel">Variant label.</param>
/// <param name="VariantSlug">Variant slug.</param>
/// <param name="Price">The lowest ask of this marketplace.</param>
/// <param name="SecondLowestPrice">The lowest ask of the cheapest other displayed marketplace with a current price.</param>
/// <param name="SavingPercent">(second lowest − price) ÷ second lowest × 100, 4 decimals; never negative.</param>
public sealed record MarketplacePageCheapestItemReadModel(
    string ItemName,
    string ItemSlug,
    string VariantLabel,
    string VariantSlug,
    PriceReadModel Price,
    PriceReadModel SecondLowestPrice,
    decimal SavingPercent)
{
    /// <summary>The slug of the game, the first part of the item page address.</summary>
    public string GameSlug { get; init; } = string.Empty;

    /// <summary>The catalogue's image key of the item, or null without a picture.</summary>
    public string? ImageSourceUrl { get; init; }
}
