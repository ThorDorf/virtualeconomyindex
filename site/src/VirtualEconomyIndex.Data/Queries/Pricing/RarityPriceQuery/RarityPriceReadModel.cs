#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <param name="RarityKey">The rarity, a key of <c>rarities</c>.</param>
/// <param name="ItemName">The item.</param>
/// <param name="ItemSlug">Its slug.</param>
/// <param name="ItemPagePath">The item page, or null while that page is hidden.</param>
/// <param name="ImageSourceUrl">The picture.</param>
/// <param name="Price">The reference price in United States dollars.</param>
public sealed record RarityPriceReadModel(
    string RarityKey,
    string ItemName,
    string ItemSlug,
    string? ItemPagePath,
    string? ImageSourceUrl,
    decimal Price);
