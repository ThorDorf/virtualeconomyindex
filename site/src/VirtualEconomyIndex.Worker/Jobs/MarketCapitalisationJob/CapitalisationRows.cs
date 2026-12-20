namespace VirtualEconomyIndex.Worker.Jobs.MarketCapitalisationJob;

/// <summary>A variant of one game with the scope keys it belongs to and its estimated supply (null: no permitted source).</summary>
public sealed record CapitalisationVariantRow(int VariantIdentifier, short ItemClassIdentifier, int? CategoryIdentifier, long? EstimatedSupply);

/// <summary>A category and its parent (null at the top level).</summary>
public sealed record CapitalisationCategoryRow(int CategoryIdentifier, int? ParentCategoryIdentifier);

/// <summary>The scopes and variants of one game.</summary>
public sealed record CapitalisationCatalogue(
    short GameIdentifier,
    IReadOnlyList<short> ItemClassIdentifiers,
    IReadOnlyList<CapitalisationCategoryRow> Categories,
    IReadOnlyList<CapitalisationVariantRow> Variants);

/// <summary>A reference price and the number of marketplaces it comes from.</summary>
public sealed record CapitalisationPrice(decimal Price, int MarketplaceCount);
