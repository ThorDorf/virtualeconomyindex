namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// A container that holds the item. <see cref="DropProbability"/> is a fraction: the explicit <c>drop_probability</c> when
/// set, otherwise the probability of the item's rarity divided by the number of items of that rarity in the container
/// (data model section 2.1, <c>container_rarity_odds</c>); <c>null</c> when neither is known.
/// </summary>
public sealed record ItemPageContainerReadModel(
    string Name,
    string Slug,
    string? RarityName,
    bool IsSpecialItem,
    decimal? DropProbability);
