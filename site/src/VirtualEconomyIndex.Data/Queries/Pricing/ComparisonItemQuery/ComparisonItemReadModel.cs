#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>What the price graph of an item page needs of the item it is compared with: its default variant and how to show it.
/// <see cref="IsPageServed"/> is false when the page of the item is hidden: it answers 404, so nothing may link to it.</summary>
public sealed record ComparisonItemReadModel(
    string Slug,
    string Name,
    string? ImageSourceUrl,
    int VariantIdentifier,
    string VariantSlug,
    string VariantLabel,
    bool IsPageServed);
