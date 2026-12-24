#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <param name="VariantIdentifier">The default variant of the item, whose price is used.</param>
/// <param name="ItemName">The item name.</param>
/// <param name="VariantLabel">The label of the variant, such as "Field-Tested".</param>
/// <param name="ImageSourceUrl">The image key of the item; null for an item without a picture.</param>
/// <param name="ClosePrice">The closing reference price of the day, or the reference price of the hour, in United States dollars or in the currency of the game (decision URL-3).</param>
/// <param name="ItemPagePath">The path of the item page, or null while that page is hidden.</param>
/// <param name="CategoryPath">The path of the category, such as "rifles/ak-47"; null for an item without one.</param>
public sealed record HigherOrLowerItemReadModel(
    int VariantIdentifier,
    string ItemName,
    string VariantLabel,
    string? ImageSourceUrl,
    decimal ClosePrice,
    string? ItemPagePath,
    string? CategoryPath = null);
