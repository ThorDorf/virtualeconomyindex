namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>One rarity tier of the collection with its items, ordered by name.</summary>
public sealed record CollectionPageTierReadModel(
    string RarityKey,
    string RarityName,
    string RarityColourHex,
    IReadOnlyList<CollectionPageItemReadModel> Items);
