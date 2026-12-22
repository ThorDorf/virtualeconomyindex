using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Tests.Pages.Collections.Collection;

/// <summary>Fakes and read model builders of the collection page tests.</summary>
internal static class CollectionTestSupport
{
    public const string CollectionPagePath = "/cs2/collections/the-kilowatt-collection/";

    public static readonly DateTime ObservedAtUtc = new(2026, 12, 16, 13, 55, 0, DateTimeKind.Utc);

    public static CollectionPageItemReadModel Item(int identifier, string slug, decimal? price, decimal? change = -4.1m) =>
        new(
            identifier,
            "Item " + slug,
            slug,
            null,
            null,
            """{"weaponName":"AK-47","finishName":"Test","minimumFloat":0.0,"maximumFloat":0.8}""",
            price is { } amount ? new PriceReadModel(amount, "USD", null, null, ObservedAtUtc) : null,
            price is null ? null : change,
            price is null ? null : 12);

    public static CollectionPageTierReadModel Tier(string name, params CollectionPageItemReadModel[] items) => new(name, name, "#ffffff", items);

    /// <summary>The read model the query returns for these tiers, highest tier first.</summary>
    public static CollectionPageReadModel Page(IndexState state, params CollectionPageTierReadModel[] tiers)
    {
        var priced = tiers.SelectMany(tier => tier.Items).Where(item => item.ReferencePrice is not null).OrderBy(item => item.ReferencePrice!.Amount).ToList();
        return new CollectionPageReadModel(
            new CollectionPageGameReadModel(1, "cs2", "Counter-Strike 2", "CS2"),
            new CollectionPageCollectionReadModel(5, "The Kilowatt Collection", "the-kilowatt-collection", null, new DateOnly(2025, 2, 6)),
            state,
            tiers,
            tiers.Sum(tier => tier.Items.Count),
            priced.Count == 0 ? null : new CollectionPagePricedItemReadModel(priced[0].Name, priced[0].Slug, priced[0].ReferencePrice!),
            priced.Count == 0 ? null : new CollectionPagePricedItemReadModel(priced[^1].Name, priced[^1].Slug, priced[^1].ReferencePrice!),
            priced.Count == 0 ? null : priced.Sum(item => item.ReferencePrice!.Amount),
            [new CollectionPageContainerReadModel("Kilowatt Case", "kilowatt-case")]);
    }

    public static CollectionPageReadModel StandardPage(IndexState state = IndexState.Indexable) => Page(
        state,
        Tier("Covert", Item(1, "covert-one", 90m), Item(2, "covert-unpriced", null)),
        Tier("Classified", Item(3, "classified-one", 12m), Item(4, "classified-two", 8m)));

    public static CollectionListCollectionReadModel Sibling(int identifier, string slug, DateOnly? releasedOn, decimal? totalValue = 10m) =>
        new(identifier, "Name " + slug, slug, null, releasedOn, 3, totalValue);

    public sealed class FakeCollectionPageQuery(CollectionPageReadModel? page) : ICollectionPageQuery
    {
        public Task<CollectionPageReadModel?> GetAsync(string gameSlug, string collectionSlug, CancellationToken cancellationToken) =>
            Task.FromResult(page);
    }

    public sealed class FakeCollectionListQuery(params CollectionListCollectionReadModel[] collections) : ICollectionListQuery
    {
        public Task<CollectionListReadModel?> GetAsync(string gameSlug, CancellationToken cancellationToken) =>
            Task.FromResult<CollectionListReadModel?>(new CollectionListReadModel(new CollectionListGameReadModel(1, "cs2", "Counter-Strike 2", "CS2"), collections));
    }

    public sealed class FakeContainerListQuery : IContainerListQuery
    {
        public Task<ContainerListReadModel?> GetAsync(string gameSlug, ContainerType? containerType, ContainerListSort sort, PagedRequest page, CancellationToken cancellationToken) =>
            Task.FromResult<ContainerListReadModel?>(new ContainerListReadModel(
                new ContainerListGameReadModel(1, "cs2", "Counter-Strike 2", "CS2"),
                [
                    new ContainerListContainerReadModel(
                        1, ContainerType.Case, "Kilowatt Case", "kilowatt-case", null, null, new DateOnly(2025, 2, 6), ItemStatus.Active,
                        new PriceReadModel(0.9m, "USD", null, null, ObservedAtUtc), 1.2m, null, 10, 0.8m, 3.39m, 0.236m, null, []),
                ],
                1));
    }
}
