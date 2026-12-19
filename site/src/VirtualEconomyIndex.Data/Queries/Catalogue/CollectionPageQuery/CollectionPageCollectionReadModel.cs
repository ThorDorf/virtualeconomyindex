namespace VirtualEconomyIndex.Data.Queries.Catalogue;

public sealed record CollectionPageCollectionReadModel(
    int Identifier,
    string Name,
    string Slug,
    string? ImageSourceUrl,
    DateOnly? ReleasedOn);
