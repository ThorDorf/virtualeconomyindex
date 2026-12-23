#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <param name="ItemName">The item name.</param>
/// <param name="ItemSlug">The slug of the item.</param>
/// <param name="VariantLabel">The label of the variant that moved.</param>
/// <param name="VariantSlug">The slug of the variant that moved.</param>
/// <param name="ImageSourceUrl">The image key of the item, or null.</param>
/// <param name="Price">The price at the time of the list, in United States dollars or in the currency of the game.</param>
/// <param name="ChangePercent">The change in 24 hours.</param>
/// <param name="ContainerPagePath">The page of a case or another container, which has no item page; null for every other item.</param>
public sealed record MoversOverviewItemReadModel(
    string ItemName,
    string ItemSlug,
    string VariantLabel,
    string VariantSlug,
    string? ImageSourceUrl,
    decimal Price,
    decimal ChangePercent,
    string? ContainerPagePath);
