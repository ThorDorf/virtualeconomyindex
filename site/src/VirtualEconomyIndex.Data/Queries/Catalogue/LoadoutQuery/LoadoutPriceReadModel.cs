namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>One version of a skin with its price in United States dollars.</summary>
public sealed record LoadoutPriceReadModel(string ItemSlug, string ItemName, string PagePath, string ImageSourceUrl, string VariantLabel, decimal Price);
