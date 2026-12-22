using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// Reads one page of the all-items sitemap in at most 3 statements when uncached: the game (cached on its own, so the page can
/// carry the catalogue cache tag of its game), the count and newest change of <c>Indexable</c> items, and the page itself.
/// </summary>
internal sealed class AllItemsPageQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery) : IAllItemsPageQuery
{
    /// <summary>The number of item links on one page (data model section 7).</summary>
    internal const int PageSize = 500;

    private const string GameCacheKeyPrefix = "AllItemsPageGame";
    private const string CacheKeyPrefix = "AllItemsPage";

    public async Task<AllItemsPageReadModel?> GetAsync(string gameSlug, int pageNumber, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageNumber, 1);

        var game = await cachedQuery.GetOrCreateAsync(
            $"{GameCacheKeyPrefix}:{gameSlug}",
            QueryCachePolicyNames.ItemList,
            [],
            token => ReadGameAsync(gameSlug, token),
            cancellationToken);

        if (game is null)
        {
            return null;
        }

        return await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{gameSlug}:{pageNumber}",
            QueryCachePolicyNames.ItemList,
            [CacheTags.Catalogue(game.GameIdentifier)],
            token => ReadPageAsync(game, pageNumber, token),
            cancellationToken);
    }

    private Task<AllItemsPageGameReadModel?> ReadGameAsync(string gameSlug, CancellationToken cancellationToken)
    {
        return context.Set<Game>()
            .AsNoTracking()
            .Where(game => game.Slug == gameSlug)
            .Select(game => new AllItemsPageGameReadModel(game.Identifier, game.Slug, game.Name, game.ShortName))
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<AllItemsPageReadModel?> ReadPageAsync(AllItemsPageGameReadModel game, int pageNumber, CancellationToken cancellationToken)
    {
        var indexableItems = IndexableItems(game.GameIdentifier);
        var totals = await indexableItems
            .GroupBy(_ => 1)
            .Select(group => new { Count = group.Count(), ModifiedAtUtc = group.Max(row => row.State.ContentChangedAtUtc) })
            .FirstOrDefaultAsync(cancellationToken);
        var totalCount = totals?.Count ?? 0;
        DateTime? modifiedAtUtc = totals is null ? null : DateTime.SpecifyKind(totals.ModifiedAtUtc, DateTimeKind.Utc);
        var pageCount = Math.Max(1, (totalCount + PageSize - 1) / PageSize);

        if (pageNumber > pageCount)
        {
            return null;
        }

        var offset = (pageNumber - 1) * PageSize;
        var items = await indexableItems
            // The star of knives and gloves is not part of the alphabet: "★ Karambit" stands under K.
            .OrderBy(row => row.Item.Name.Replace("★ ", string.Empty))
            .ThenBy(row => row.Item.Identifier)
            .Skip(offset)
            .Take(PageSize)
            .Select(row => new AllItemsPageItemReadModel(row.Item.Name, row.State.UrlPath))
            .ToListAsync(cancellationToken);

        return new AllItemsPageReadModel(game, pageNumber, pageCount, totalCount, modifiedAtUtc, items);
    }

    /// <summary>The item page states of the game that are <c>Indexable</c>, each joined to its item (one statement when executed).</summary>
    private IQueryable<AllItemsPageIndexableItemRow> IndexableItems(short gameIdentifier)
    {
        return from state in context.Set<PageIndexState>().AsNoTracking()
               join item in context.Set<Item>().AsNoTracking()
                   on state.EntityIdentifier equals (int?)item.Identifier
               where state.GameIdentifier == gameIdentifier
                   && state.PageType == PageType.Item
                   && state.State == IndexState.Indexable
               select new AllItemsPageIndexableItemRow { State = state, Item = item };
    }
}
