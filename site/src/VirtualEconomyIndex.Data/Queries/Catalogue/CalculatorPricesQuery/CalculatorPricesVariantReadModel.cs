namespace VirtualEconomyIndex.Data.Queries;

/// <summary>One variant with its reference price (null when it has none) and its current prices on displayed marketplaces, ordered by marketplace name.</summary>
public sealed record CalculatorPricesVariantReadModel(
    int Identifier,
    string? MarketHashName,
    string ItemName,
    string ItemSlug,
    string VariantLabel,
    string VariantSlug,
    string? AttributesJson,
    PriceReadModel? ReferencePrice,
    IReadOnlyList<CalculatorPricesMarketplaceReadModel> Marketplaces);
