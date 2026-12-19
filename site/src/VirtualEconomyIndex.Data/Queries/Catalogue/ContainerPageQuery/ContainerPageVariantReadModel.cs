namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A variant of a content item with the amount of its reference price in United States dollars, <c>null</c> when it has none.</summary>
public sealed record ContainerPageVariantReadModel(
    int Identifier,
    string Label,
    string? AttributesJson,
    decimal? ReferencePriceAmount);
