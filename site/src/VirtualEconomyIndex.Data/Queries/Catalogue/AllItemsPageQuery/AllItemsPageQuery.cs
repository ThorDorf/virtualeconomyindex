using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// Reads one page of the all-items sitemap in at most 4 statements when uncached: the game (cached on its own, so the page can
/// carry the catalogue cache tag of its game), the count and newest change of the served items, their letters or price steps, and the page itself.
/// </summary>
internal sealed class AllItemsPageQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery) : IAllItemsPageQuery
{
    /// <summary>The number of item links on one page (data model section 7).</summary>
    internal const int PageSize = 500;

    private const string GameCacheKeyPrefix = "AllItemsPageGame";
    private const string Star = "★ ";
    private const string CacheKeyPrefix = "AllItemsPage";

    public async Task<AllItemsPageReadModel?> GetAsync(string gameSlug, AllItemsSort order, int pageNumber, CancellationToken cancellationToken)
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
            $"{CacheKeyPrefix}:{gameSlug}:{order}:{pageNumber}",
            QueryCachePolicyNames.ItemList,
            [CacheTags.Catalogue(game.GameIdentifier), CacheTags.Prices(game.GameIdentifier)],
            token => ReadPageAsync(game, order, pageNumber, token),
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

    private async Task<AllItemsPageReadModel?> ReadPageAsync(AllItemsPageGameReadModel game, AllItemsSort order, int pageNumber, CancellationToken cancellationToken)
    {
        var servedItems = ServedItems(game.GameIdentifier);
        var totals = await servedItems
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
        // The star of knives and gloves is not part of the alphabet: "★ Karambit" stands under K.
        var ordered = order == AllItemsSort.Name
            ? servedItems.OrderBy(row => row.Item.Name.Replace(Star, string.Empty))
            : servedItems.OrderBy(row => row.Price == null).ThenByDescending(row => row.Price).ThenBy(row => row.Item.Name);
        var items = await ordered
            .ThenBy(row => row.Item.Identifier)
            .Skip(offset)
            .Take(PageSize)
            .Select(row => new AllItemsPageItemReadModel(row.Item.Name, row.State.UrlPath, row.Item.ImageSourceUrl, row.Price))
            .ToListAsync(cancellationToken);

        return new AllItemsPageReadModel(game, pageNumber, pageCount, totalCount, modifiedAtUtc, items, await ReadGroupsAsync(servedItems, order, cancellationToken));
    }

    /// <summary>The letters or price steps of all pages, in the order of the items (one statement).</summary>
    private static async Task<IReadOnlyList<AllItemsPageGroupReadModel>> ReadGroupsAsync(
        IQueryable<AllItemsPageItemRow> servedItems, AllItemsSort order, CancellationToken cancellationToken)
    {
        if (order == AllItemsSort.Name)
        {
            return await servedItems
                .GroupBy(row => row.Item.Name.Replace(Star, string.Empty).Substring(0, 1))
                .OrderBy(group => group.Key)
                .Select(group => new AllItemsPageGroupReadModel(group.Key, null, group.Count()))
                .ToListAsync(cancellationToken);
        }

        // The same step as AllItemsPrice.MagnitudeOf, which a statement cannot call.
        var steps = await servedItems
            .GroupBy(row => row.Price == null ? (int?)null : row.Price < 1m ? AllItemsPrice.LowestMagnitude : (int)Math.Floor(Math.Log10((double)row.Price)))
            .Select(group => new { group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        return steps
            .OrderByDescending(step => step.Key ?? int.MinValue)
            .Select(step => new AllItemsPageGroupReadModel(null, step.Key, step.Count))
            .ToList();
    }

    /// <summary>The item page states of the game that are served, <c>NoIndex</c> included, each joined to its item and price (one statement when executed).</summary>
    private IQueryable<AllItemsPageItemRow> ServedItems(short gameIdentifier)
    {
        return from state in context.Set<PageIndexState>().AsNoTracking()
               join item in context.Set<Item>().AsNoTracking()
                   on state.EntityIdentifier equals (int?)item.Identifier
               join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                   on item.DefaultVariantIdentifier equals (int?)referencePrice.VariantIdentifier into referencePrices
               from referencePrice in referencePrices.DefaultIfEmpty()
               where state.GameIdentifier == gameIdentifier
                   && state.PageType == PageType.Item
                   && state.State != IndexState.Hidden
               select new AllItemsPageItemRow { State = state, Item = item, Price = referencePrice!.Price };
    }
}
