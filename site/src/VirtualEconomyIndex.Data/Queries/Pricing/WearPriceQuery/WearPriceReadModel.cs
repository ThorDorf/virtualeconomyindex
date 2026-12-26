#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <param name="ItemName">The item.</param>
/// <param name="ItemSlug">Its slug.</param>
/// <param name="ItemPagePath">The item page, or null while that page is hidden.</param>
/// <param name="ImageSourceUrl">The picture.</param>
/// <param name="Prices">The reference price in United States dollars by the slug of the wear; a wear without a price is left out.</param>
public sealed record WearPriceReadModel(
    string ItemName,
    string ItemSlug,
    string? ItemPagePath,
    string? ImageSourceUrl,
    IReadOnlyDictionary<string, decimal> Prices);
