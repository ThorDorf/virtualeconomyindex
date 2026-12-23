using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// A container that holds the item. <see cref="DropProbability"/> is a fraction: the explicit <c>drop_probability</c> when
/// set, otherwise the probability of the item's rarity divided by the number of items of that rarity in the container
/// (data model section 2.1, <c>container_rarity_odds</c>); <c>null</c> when neither is known.
/// <see cref="IsPageServed"/> is true when the container has a page that is not <c>Hidden</c>; a hidden page answers 404.
/// </summary>
public sealed record ItemPageContainerReadModel(
    string Name,
    string Slug,
    ContainerType ContainerType,
    bool IsPageServed,
    string? RarityName,
    bool IsSpecialItem,
    decimal? DropProbability)
{
    /// <summary>The picture of the container, or null.</summary>
    public string? ImageSourceUrl { get; init; }
}
