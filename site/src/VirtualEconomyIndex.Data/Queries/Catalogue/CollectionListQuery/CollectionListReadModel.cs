namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>All collections of one game.</summary>
public sealed record CollectionListReadModel(
    CollectionListGameReadModel Game,
    IReadOnlyList<CollectionListCollectionReadModel> Collections);
