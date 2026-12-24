#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>An item somebody owns.</summary>
/// <param name="ItemName">The name of the item without its variant.</param>
/// <param name="VariantLabel">The label of the variant, such as "Field-Tested".</param>
/// <param name="CategoryPath">The path of its category, or null.</param>
/// <param name="ImageSourceUrl">The key of its picture, or null.</param>
/// <param name="PagePath">The address of its page, or null when it has none.</param>
/// <param name="VariantPath">The address of this variant, or that of the item for its default variant; null when it has none.</param>
/// <param name="Price">Today's reference price.</param>
/// <param name="StartPrice">The middle one of the closes at the start of the period, so that one odd day does not count; null without a close.</param>
public sealed record OwnedItemReadModel(
    string ItemName,
    string VariantLabel,
    string? CategoryPath,
    string? ImageSourceUrl,
    string? PagePath,
    string? VariantPath,
    decimal Price,
    decimal? StartPrice);
