using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// The collection page. <see cref="TotalValue"/> is the sum of the default variants' reference prices (<c>null</c> when no
/// item is priced); <see cref="ItemCount"/> counts every item of the collection.
/// </summary>
public sealed record CollectionPageReadModel(
    CollectionPageGameReadModel Game,
    CollectionPageCollectionReadModel Collection,
    IndexState IndexState,
    IReadOnlyList<CollectionPageTierReadModel> Tiers,
    int ItemCount,
    CollectionPagePricedItemReadModel? CheapestItem,
    CollectionPagePricedItemReadModel? MostExpensiveItem,
    decimal? TotalValue,
    IReadOnlyList<CollectionPageContainerReadModel> Containers);
