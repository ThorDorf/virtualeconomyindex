#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The prices of the items of several collections.</summary>
public sealed record CollectionItemPricesReadModel(short GameIdentifier, IReadOnlyList<CollectionItemPriceReadModel> Items);

/// <summary>One item with the price of its default variant.</summary>
/// <param name="GroupSlug">The slug of its collection, or its own where it was asked for by itself.</param>
/// <param name="GroupName">The name of its collection, or its own.</param>
/// <param name="Name">The name of the item.</param>
/// <param name="Slug">The slug of the item.</param>
/// <param name="ImageSourceUrl">The picture key.</param>
/// <param name="VariantIdentifier">The default variant.</param>
/// <param name="Price">The reference price now.</param>
/// <param name="MarketplaceCount">How many marketplaces it is made of.</param>
/// <param name="ChangePercent24Hours">The change over the last 24 hours, where it is known.</param>
/// <param name="PriceThen">The close of the day asked for, or null.</param>
public sealed record CollectionItemPriceReadModel(
    string GroupSlug,
    string GroupName,
    string Name,
    string Slug,
    string? ImageSourceUrl,
    int VariantIdentifier,
    decimal Price,
    int MarketplaceCount,
    decimal? ChangePercent24Hours,
    decimal? PriceThen);
