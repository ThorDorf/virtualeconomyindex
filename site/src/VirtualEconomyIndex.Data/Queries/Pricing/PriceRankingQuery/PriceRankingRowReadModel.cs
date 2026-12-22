#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <param name="ItemName">The item.</param>
/// <param name="VariantLabel">The variant that ranks, such as "Battle-Scarred".</param>
/// <param name="ItemSlug">The slug of the item.</param>
/// <param name="VariantSlug">The slug of the variant.</param>
/// <param name="ItemPagePath">The item page, or null while that page is hidden.</param>
/// <param name="ReferencePrice">The reference price of the variant.</param>
/// <param name="LowestPrice">The lowest price asked for it, with the marketplace; null when no marketplace is known.</param>
/// <param name="ChangePercent7Days">The change of the reference price over 7 days, or null.</param>
/// <param name="ChangePercent30Days">The change of the reference price over 30 days, or null.</param>
/// <param name="MarketplaceCount">How many marketplaces have it for sale.</param>
/// <param name="LowestMarketplaceSlug">The slug of the marketplace with the lowest price, or null.</param>
public sealed record PriceRankingRowReadModel(
    string ItemName,
    string VariantLabel,
    string ItemSlug,
    string VariantSlug,
    string? ItemPagePath,
    PriceReadModel ReferencePrice,
    PriceReadModel? LowestPrice,
    decimal? ChangePercent7Days,
    decimal? ChangePercent30Days,
    int MarketplaceCount,
    string? LowestMarketplaceSlug);
