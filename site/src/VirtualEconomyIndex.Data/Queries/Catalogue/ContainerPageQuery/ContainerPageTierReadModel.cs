namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// One rarity tier of the contents. <see cref="TierProbability"/> comes from <c>container_rarity_odds</c> and is
/// <c>null</c> when the container has no odds for the rarity.
/// </summary>
public sealed record ContainerPageTierReadModel(
    string RarityKey,
    string RarityName,
    string RarityColourHex,
    decimal? TierProbability,
    IReadOnlyList<ContainerPageItemReadModel> Items);
