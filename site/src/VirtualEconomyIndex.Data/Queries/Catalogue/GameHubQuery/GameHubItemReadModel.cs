namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A newly released item. <paramref name="ReferencePrice"/> is that of the default variant, null when it has none.</summary>
public sealed record GameHubItemReadModel(
    int Identifier,
    string Name,
    string Slug,
    string? ImageFileName,
    string? ImageSourceUrl,
    DateOnly? ReleasedOn,
    string? RarityName,
    string? RarityColourHex,
    PriceReadModel? ReferencePrice);
