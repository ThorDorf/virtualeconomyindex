using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// Reads the collection page in at most 4 statements: the identifiers (cached on their own, so the read model can be cached
/// with the tags <c>prices:{gameIdentifier}</c> and <c>catalogue:{gameIdentifier}</c>), the collection with its game and page
/// state, the items (by the primary key of <c>collection_items</c>) with their rarity and the reference price of their default
/// variant, and the containers whose contents include an item of the collection.
/// </summary>
/// <remarks>
/// Tiers are the rarities of the items, ordered by <c>sort_order</c> descending; items in a tier are ordered by name. An item
/// without a rarity belongs to no tier but counts in <c>ItemCount</c> and the price summary.
/// </remarks>
internal sealed class CollectionPageQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery) : ICollectionPageQuery
{
    private const string CacheKeyPrefix = "CollectionPage";
    private const string IdentifiersCacheKeyPrefix = "CollectionPageIdentifiers";

    private static readonly string ReferenceCurrencyCode = CurrencyCode.UnitedStatesDollar.Value;

    public async Task<CollectionPageReadModel?> GetAsync(string gameSlug, string collectionSlug, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentNullException.ThrowIfNull(collectionSlug);

        var identifiers = await cachedQuery.GetOrCreateAsync(
            $"{IdentifiersCacheKeyPrefix}:{gameSlug}:{collectionSlug}",
            QueryCachePolicyNames.ItemPage,
            [],
            token => ReadIdentifiersAsync(gameSlug, collectionSlug, token),
            cancellationToken);

        if (identifiers is null)
        {
            return null;
        }

        return await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{gameSlug}:{collectionSlug}",
            QueryCachePolicyNames.ItemPage,
            [CacheTags.Prices(identifiers.GameIdentifier), CacheTags.Catalogue(identifiers.GameIdentifier)],
            token => ReadAsync(identifiers.CollectionIdentifier, token),
            cancellationToken);
    }

    private async Task<CollectionPageIdentifiers?> ReadIdentifiersAsync(string gameSlug, string collectionSlug, CancellationToken cancellationToken)
    {
        return await (
                from collection in context.Set<Collection>().AsNoTracking()
                join game in context.Set<Game>().AsNoTracking() on collection.GameIdentifier equals game.Identifier
                where game.Slug == gameSlug && collection.Slug == collectionSlug
                select new CollectionPageIdentifiers(collection.Identifier, collection.GameIdentifier))
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<CollectionPageReadModel?> ReadAsync(int collectionIdentifier, CancellationToken cancellationToken)
    {
        var header = await ReadHeaderAsync(collectionIdentifier, cancellationToken);
        if (header is null)
        {
            return null;
        }

        var itemRows = await ReadItemRowsAsync(collectionIdentifier, cancellationToken);
        var containers = await ReadContainersAsync(collectionIdentifier, cancellationToken);

        var priced = itemRows
            .Where(row => row is { ReferencePrice: not null, CalculatedAtUtc: not null })
            .ToList();
        var cheapest = priced.OrderBy(row => row.ReferencePrice).ThenBy(row => row.ItemIdentifier).FirstOrDefault();
        var mostExpensive = priced.OrderByDescending(row => row.ReferencePrice).ThenBy(row => row.ItemIdentifier).FirstOrDefault();

        return new CollectionPageReadModel(
            new CollectionPageGameReadModel(header.GameIdentifier, header.GameSlug, header.GameName, header.GameShortName),
            new CollectionPageCollectionReadModel(header.Identifier, header.Name, header.Slug, header.ImageSourceUrl, header.ReleasedOn),
            header.IndexState ?? IndexState.Hidden,
            BuildTiers(itemRows),
            itemRows.Count,
            cheapest is null ? null : ToPricedItem(cheapest),
            mostExpensive is null ? null : ToPricedItem(mostExpensive),
            priced.Count == 0 ? null : priced.Sum(row => row.ReferencePrice!.Value),
            containers);
    }

    private async Task<CollectionPageHeaderRow?> ReadHeaderAsync(int collectionIdentifier, CancellationToken cancellationToken)
    {
        return await (
                from collection in context.Set<Collection>().AsNoTracking()
                where collection.Identifier == collectionIdentifier
                join game in context.Set<Game>().AsNoTracking() on collection.GameIdentifier equals game.Identifier
                select new CollectionPageHeaderRow
                {
                    GameIdentifier = game.Identifier,
                    GameSlug = game.Slug,
                    GameName = game.Name,
                    GameShortName = game.ShortName,
                    Identifier = collection.Identifier,
                    Name = collection.Name,
                    Slug = collection.Slug,
                    ImageSourceUrl = collection.ImageSourceUrl,
                    ReleasedOnYear = collection.ReleasedOn.HasValue ? collection.ReleasedOn!.Value.Year : null,
                    ReleasedOnMonth = collection.ReleasedOn.HasValue ? collection.ReleasedOn!.Value.Month : null,
                    ReleasedOnDay = collection.ReleasedOn.HasValue ? collection.ReleasedOn!.Value.Day : null,
                    IndexState = context.Set<PageIndexState>()
                        .Where(state => state.PageType == PageType.Collection && state.EntityIdentifier == collection.Identifier)
                        .Select(state => (IndexState?)state.State)
                        .FirstOrDefault(),
                })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<List<CollectionPageItemRow>> ReadItemRowsAsync(int collectionIdentifier, CancellationToken cancellationToken)
    {
        return await (
                from collectionItem in context.Set<CollectionItem>().AsNoTracking()
                where collectionItem.CollectionIdentifier == collectionIdentifier
                join item in context.Set<Item>().AsNoTracking() on collectionItem.ItemIdentifier equals item.Identifier
                join rarity in context.Set<Rarity>().AsNoTracking()
                    on item.RarityIdentifier equals (short?)rarity.Identifier into rarities
                from rarity in rarities.DefaultIfEmpty()
                join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                    on item.DefaultVariantIdentifier equals (int?)referencePrice.VariantIdentifier into referencePrices
                from referencePrice in referencePrices.DefaultIfEmpty()
                orderby item.Name, item.Identifier
                select new CollectionPageItemRow
                {
                    ItemIdentifier = item.Identifier,
                    Name = item.Name,
                    Slug = item.Slug,
                    ImageSourceUrl = item.ImageSourceUrl,
                    ImageFileName = item.ImageFileName,
                    AttributesJson = item.AttributesJson,
                    RarityIdentifier = item.RarityIdentifier,
                    RarityKey = rarity!.RarityKey,
                    RarityName = rarity.Name,
                    RarityColourHex = rarity.ColourHex,
                    RaritySortOrder = (short?)rarity.SortOrder,
                    ReferencePrice = referencePrice!.Price,
                    CalculatedAtUtc = (DateTime?)referencePrice.CalculatedAtUtc,
                    ChangePercent30Days = referencePrice.ChangePercent30Days,
                    TotalQuantity = (int?)referencePrice.TotalQuantity,
                })
            .ToListAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<CollectionPageContainerReadModel>> ReadContainersAsync(
        int collectionIdentifier,
        CancellationToken cancellationToken)
    {
        return await (
                from container in context.Set<Container>().AsNoTracking()
                join item in context.Set<Item>().AsNoTracking() on container.ItemIdentifier equals item.Identifier
                where context.Set<ContainerContent>().Any(content =>
                    content.ContainerIdentifier == container.Identifier
                    && context.Set<CollectionItem>().Any(collectionItem =>
                        collectionItem.CollectionIdentifier == collectionIdentifier && collectionItem.ItemIdentifier == content.ItemIdentifier))
                orderby item.Name, item.Identifier
                select new CollectionPageContainerReadModel(item.Name, item.Slug))
            .ToListAsync(cancellationToken);
    }

    internal static IReadOnlyList<CollectionPageTierReadModel> BuildTiers(IReadOnlyList<CollectionPageItemRow> itemRows)
    {
        return itemRows
            .Where(row => row is { RarityIdentifier: not null, RarityKey: not null, RarityName: not null, RarityColourHex: not null, RaritySortOrder: not null })
            .GroupBy(row => row.RarityIdentifier!.Value)
            .Select(group => group.First())
            .OrderByDescending(row => row.RaritySortOrder)
            .ThenBy(row => row.RarityIdentifier)
            .Select(first => new CollectionPageTierReadModel(
                first.RarityKey!,
                first.RarityName!,
                first.RarityColourHex!,
                itemRows
                    .Where(row => row.RarityIdentifier == first.RarityIdentifier)
                    .Select(ToItem)
                    .ToList()))
            .ToList();
    }

    private static CollectionPageItemReadModel ToItem(CollectionPageItemRow row) =>
        new(
            row.ItemIdentifier,
            row.Name,
            row.Slug,
            row.ImageSourceUrl,
            row.ImageFileName,
            row.AttributesJson,
            ToReferencePrice(row.ReferencePrice, row.CalculatedAtUtc),
            row.ChangePercent30Days,
            row.TotalQuantity);

    private static CollectionPagePricedItemReadModel ToPricedItem(CollectionPageItemRow row) =>
        new(row.Name, row.Slug, ToReferencePrice(row.ReferencePrice, row.CalculatedAtUtc)!);

    private static PriceReadModel? ToReferencePrice(decimal? amount, DateTime? calculatedAtUtc) =>
        amount is { } value && calculatedAtUtc is { } calculated
            ? new PriceReadModel(value, ReferenceCurrencyCode, null, null, DateTime.SpecifyKind(calculated, DateTimeKind.Utc))
            : null;
}
