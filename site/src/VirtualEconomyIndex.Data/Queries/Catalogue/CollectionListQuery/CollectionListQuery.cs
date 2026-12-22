using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// Reads the collection list of a game in at most 2 statements: the game (cached on its own, so the read model can carry its
/// cache tags) and the collections with their item count and total value in one statement.
/// </summary>
/// <remarks>
/// The item count and total value are correlated subqueries on <c>collection_items</c>, which is read through its primary key
/// <c>(collection_identifier, item_identifier)</c>. The total value sums the reference price of each item's default variant,
/// and the picture is that of the item with the highest of those prices.
/// </remarks>
internal sealed class CollectionListQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery) : ICollectionListQuery
{
    private const string CacheKeyPrefix = "CollectionList";
    private const string ScopeCacheKeyPrefix = "CollectionListScope";

    public async Task<CollectionListReadModel?> GetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);

        var scope = await cachedQuery.GetOrCreateAsync(
            $"{ScopeCacheKeyPrefix}:{gameSlug}",
            QueryCachePolicyNames.ItemList,
            [],
            token => ReadScopeAsync(gameSlug, token),
            cancellationToken);

        if (scope is null)
        {
            return null;
        }

        return await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{gameSlug}",
            QueryCachePolicyNames.ItemList,
            [CacheTags.Prices(scope.GameIdentifier), CacheTags.Catalogue(scope.GameIdentifier)],
            token => ReadAsync(scope, token),
            cancellationToken);
    }

    private async Task<CollectionListScope?> ReadScopeAsync(string gameSlug, CancellationToken cancellationToken) =>
        await context.Set<Game>()
            .AsNoTracking()
            .Where(game => game.Slug == gameSlug)
            .Select(game => new CollectionListScope(game.Identifier, game.Slug, game.Name, game.ShortName))
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<CollectionListReadModel?> ReadAsync(CollectionListScope scope, CancellationToken cancellationToken)
    {
        var rows = await Project(scope.GameIdentifier).ToListAsync(cancellationToken);

        return new CollectionListReadModel(
            new CollectionListGameReadModel(scope.GameIdentifier, scope.GameSlug, scope.GameName, scope.GameShortName),
            rows.Select(ToCollection).ToList());
    }

    private IQueryable<CollectionListRow> Project(short gameIdentifier) =>
        context.Set<Collection>()
            .AsNoTracking()
            .Where(collection => collection.GameIdentifier == gameIdentifier)
            .OrderByDescending(collection => collection.ReleasedOn)
            .ThenBy(collection => collection.Name)
            .ThenBy(collection => collection.Slug)
            .Select(collection => new CollectionListRow
            {
                CollectionIdentifier = collection.Identifier,
                Name = collection.Name,
                Slug = collection.Slug,
                ImageSourceUrl = collection.ImageSourceUrl,
                ReleasedOnYear = (int?)collection.ReleasedOn!.Value.Year,
                ReleasedOnMonth = (int?)collection.ReleasedOn!.Value.Month,
                ReleasedOnDay = (int?)collection.ReleasedOn!.Value.Day,
                ItemCount = context.Set<CollectionItem>()
                    .Count(collectionItem => collectionItem.CollectionIdentifier == collection.Identifier),
                TotalValue = context.Set<CollectionItem>()
                    .Where(collectionItem => collectionItem.CollectionIdentifier == collection.Identifier)
                    .Sum(collectionItem => (decimal?)context.Set<ReferencePrice>()
                        .Where(referencePrice => referencePrice.VariantIdentifier == collectionItem.Item!.DefaultVariantIdentifier)
                        .Select(referencePrice => referencePrice.Price)
                        .FirstOrDefault()),
                NewestPriceAtUtc = context.Set<CollectionItem>()
                    .Where(collectionItem => collectionItem.CollectionIdentifier == collection.Identifier)
                    .Max(collectionItem => context.Set<ReferencePrice>()
                        .Where(referencePrice => referencePrice.VariantIdentifier == collectionItem.Item!.DefaultVariantIdentifier
                            && referencePrice.Price != null)
                        .Select(referencePrice => (DateTime?)referencePrice.CalculatedAtUtc)
                        .FirstOrDefault()),
                DearestItemImageSourceUrl = context.Set<CollectionItem>()
                    .Where(collectionItem => collectionItem.CollectionIdentifier == collection.Identifier && collectionItem.Item!.ImageSourceUrl != null)
                    .OrderByDescending(collectionItem => context.Set<ReferencePrice>()
                        .Where(referencePrice => referencePrice.VariantIdentifier == collectionItem.Item!.DefaultVariantIdentifier)
                        .Select(referencePrice => referencePrice.Price)
                        .FirstOrDefault())
                    .ThenBy(collectionItem => collectionItem.ItemIdentifier)
                    .Select(collectionItem => collectionItem.Item!.ImageSourceUrl)
                    .FirstOrDefault(),
            });

    private static CollectionListCollectionReadModel ToCollection(CollectionListRow row) =>
        new(
            row.CollectionIdentifier,
            row.Name,
            row.Slug,
            row.ImageSourceUrl,
            ToDate(row.ReleasedOnYear, row.ReleasedOnMonth, row.ReleasedOnDay),
            row.ItemCount,
            row.TotalValue,
            row.NewestPriceAtUtc is { } newest ? DateTime.SpecifyKind(newest, DateTimeKind.Utc) : null,
            row.DearestItemImageSourceUrl);

    private static DateOnly? ToDate(int? year, int? month, int? day) =>
        year is { } y && month is { } m && day is { } d ? new DateOnly(y, m, d) : null;
}
