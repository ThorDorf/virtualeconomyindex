namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A related item card; <see cref="ReferencePrice"/> is that of its default variant, <c>null</c> when it has none.</summary>
public sealed record ItemPageRelatedItemReadModel(
    int Identifier,
    string Name,
    string Slug,
    string? ImageSourceUrl,
    string? ImageFileName,
    PriceReadModel? ReferencePrice);
