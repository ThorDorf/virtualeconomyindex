using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// Reads one page of all items in at most 4 statements when uncached: the game (cached on its own, so the page can carry the
/// catalogue cache tag of its game), the count and newest change of the served items, their letters, and the page itself.
/// The choices that narrow the list down are read on their own, because the navigation of every page needs only the count.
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
    private const string CategoriesCacheKeyPrefix = "AllItemsCategories";
    private const string ChoicesCacheKeyPrefix = "AllItemsChoices";
    private const char CategorySeparator = '/';

    public async Task<AllItemsPageReadModel?> GetAsync(string gameSlug, AllItemsSort order, AllItemsFilter filter, int pageNumber, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);
        ArgumentNullException.ThrowIfNull(filter);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageNumber, 1);

        var game = await GetGameAsync(gameSlug, cancellationToken);
        if (game is null)
        {
            return null;
        }

        return await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{gameSlug}:{order}:{KeyOf(filter)}:{pageNumber}",
            QueryCachePolicyNames.ItemList,
            [CacheTags.Catalogue(game.GameIdentifier), CacheTags.Prices(game.GameIdentifier)],
            token => ReadPageAsync(game, order, filter, pageNumber, token),
            cancellationToken);
    }

    public async Task<AllItemsChoicesReadModel?> GetChoicesAsync(string gameSlug, AllItemsFilter filter, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);
        ArgumentNullException.ThrowIfNull(filter);
        if (await GetGameAsync(gameSlug, cancellationToken) is not { } game)
        {
            return null;
        }

        // Read on its own and first, so that made up kinds never fill the cache.
        var categories = await cachedQuery.GetOrCreateAsync(
            $"{CategoriesCacheKeyPrefix}:{gameSlug}",
            QueryCachePolicyNames.ItemList,
            [CacheTags.Catalogue(game.GameIdentifier)],
            async token => await context.Set<ItemCategory>()
                .AsNoTracking()
                .Where(category => category.GameIdentifier == game.GameIdentifier)
                .Select(category => new CategoryRow(category.Identifier, category.Path, category.Name, category.ItemCount))
                .ToListAsync(token),
            cancellationToken) ?? [];
        if (filter.CategoryPath is not null && !categories.Any(category => category.Path == filter.CategoryPath))
        {
            return null;
        }

        return await cachedQuery.GetOrCreateAsync(
            $"{ChoicesCacheKeyPrefix}:{gameSlug}:{KeyOf(filter)}",
            QueryCachePolicyNames.ItemList,
            [CacheTags.Catalogue(game.GameIdentifier), CacheTags.Prices(game.GameIdentifier)],
            token => ReadChoicesAsync(game, categories, filter, token),
            cancellationToken);
    }

    private Task<AllItemsPageGameReadModel?> GetGameAsync(string gameSlug, CancellationToken cancellationToken) => cachedQuery.GetOrCreateAsync(
        $"{GameCacheKeyPrefix}:{gameSlug}",
        QueryCachePolicyNames.ItemList,
        [],
        token => ReadGameAsync(gameSlug, token),
        cancellationToken);

    private static string KeyOf(AllItemsFilter filter) =>
        string.Create(CultureInfo.InvariantCulture, $"{filter.CategoryPath}:{filter.FromPrice}:{filter.BelowPrice}:{filter.Week}");

    private Task<AllItemsPageGameReadModel?> ReadGameAsync(string gameSlug, CancellationToken cancellationToken)
    {
        return context.Set<Game>()
            .AsNoTracking()
            .Where(game => game.Slug == gameSlug)
            .Select(game => new AllItemsPageGameReadModel(game.Identifier, game.Slug, game.Name, game.ShortName))
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<AllItemsPageReadModel?> ReadPageAsync(AllItemsPageGameReadModel game, AllItemsSort order, AllItemsFilter filter, int pageNumber, CancellationToken cancellationToken)
    {
        var servedItems = Narrow(ServedItems(game.GameIdentifier), game.GameIdentifier, filter);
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
        var ordered = order switch
        {
            AllItemsSort.Name => servedItems.OrderBy(row => row.Item.Name.Replace(Star, string.Empty)),
            AllItemsSort.PriceAscending => servedItems.OrderBy(row => row.Price == null).ThenBy(row => row.Price).ThenBy(row => row.Item.Name),
            _ => servedItems.OrderBy(row => row.Price == null).ThenByDescending(row => row.Price).ThenBy(row => row.Item.Name),
        };
        var items = await ordered
            .ThenBy(row => row.Item.Identifier)
            .Skip(offset)
            .Take(PageSize)
            .Select(row => new AllItemsPageItemReadModel(row.Item.Name, row.State.UrlPath, row.Item.ImageSourceUrl, row.Price, row.ChangePercent7Days, row.Item.Category!.Path))
            .ToListAsync(cancellationToken);

        return new AllItemsPageReadModel(game, pageNumber, pageCount, totalCount, modifiedAtUtc, items, order == AllItemsSort.Name ? await ReadLettersAsync(servedItems, cancellationToken) : []);
    }

    /// <summary>The first letters of all names in alphabetical order (one statement).</summary>
    private static async Task<IReadOnlyList<AllItemsPageGroupReadModel>> ReadLettersAsync(IQueryable<AllItemsPageItemRow> servedItems, CancellationToken cancellationToken)
    {
        return await servedItems
            .GroupBy(row => row.Item.Name.Replace(Star, string.Empty).Substring(0, 1))
            .OrderBy(group => group.Key)
            .Select(group => new AllItemsPageGroupReadModel(group.Key, group.Count()))
            .ToListAsync(cancellationToken);
    }

    /// <summary>Counts the items behind every choice in 3 statements, 4 when something besides a price is chosen.</summary>
    private async Task<AllItemsChoicesReadModel?> ReadChoicesAsync(
        AllItemsPageGameReadModel game, IReadOnlyList<CategoryRow> categories, AllItemsFilter filter, CancellationToken cancellationToken)
    {
        var served = ServedItems(game.GameIdentifier);
        IQueryable<AllItemsPageItemRow> Rows(AllItemsFilter choice) => Narrow(served, game.GameIdentifier, choice);

        var countByCategory = await Rows(filter with { CategoryPath = null })
            .GroupBy(row => row.Item.CategoryIdentifier)
            .Select(group => new { group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        var pathOf = categories.ToDictionary(category => category.Identifier, category => category.Path);
        var countByKind = countByCategory
            .Where(row => row.Key is { } identifier && pathOf.ContainsKey(identifier))
            .GroupBy(row => pathOf[row.Key!.Value].Split(CategorySeparator)[0], StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Sum(row => row.Count), StringComparer.Ordinal);

        var everyStep = await ReadPriceStepsAsync(served, cancellationToken);
        var otherChoices = filter with { FromPrice = null, BelowPrice = null };
        var steps = otherChoices.IsActive ? await ReadPriceStepsAsync(Rows(otherChoices), cancellationToken) : everyStep;
        var week = await Rows(filter with { Week = null })
            .GroupBy(_ => 1)
            .Select(group => new { Count = group.Count(), Up = group.Count(row => row.ChangePercent7Days > 0m), Down = group.Count(row => row.ChangePercent7Days < 0m) })
            .FirstOrDefaultAsync(cancellationToken);

        return new AllItemsChoicesReadModel(
            categories
                .Where(category => !category.Path.Contains(CategorySeparator))
                .OrderByDescending(category => category.ItemCount)
                .ThenBy(category => category.Name, StringComparer.Ordinal)
                .Select(category => new AllItemsCategoryReadModel(category.Path, category.Name, countByKind.GetValueOrDefault(category.Path)))
                .ToList(),
            countByCategory.Sum(row => row.Count),
            steps,
            everyStep,
            week?.Count ?? 0,
            week?.Up ?? 0,
            week?.Down ?? 0);
    }

    private static async Task<IReadOnlyList<AllItemsPriceStepReadModel>> ReadPriceStepsAsync(IQueryable<AllItemsPageItemRow> items, CancellationToken cancellationToken)
    {
        // The same step as AllItemsPrice.MagnitudeOf, which a statement cannot call.
        var steps = await items
            .GroupBy(row => row.Price == null ? (int?)null : row.Price < 1m ? AllItemsPrice.LowestMagnitude : (int)Math.Floor(Math.Log10((double)row.Price)))
            .Select(group => new { group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        return steps
            .OrderByDescending(step => step.Key ?? int.MinValue)
            .Select(step => new AllItemsPriceStepReadModel(step.Key, step.Count))
            .ToList();
    }

    private IQueryable<AllItemsPageItemRow> Narrow(IQueryable<AllItemsPageItemRow> items, short gameIdentifier, AllItemsFilter filter)
    {
        if (filter.CategoryPath is { } path)
        {
            var below = path + CategorySeparator;
            var categories = context.Set<ItemCategory>()
                .Where(category => category.GameIdentifier == gameIdentifier && (category.Path == path || category.Path.StartsWith(below)))
                .Select(category => (int?)category.Identifier);
            items = items.Where(row => categories.Contains(row.Item.CategoryIdentifier));
        }

        if (filter.FromPrice is { } from)
        {
            items = items.Where(row => row.Price >= from);
        }

        if (filter.BelowPrice is { } limit)
        {
            items = items.Where(row => row.Price < limit);
        }

        return filter.Week switch
        {
            AllItemsWeek.Up => items.Where(row => row.ChangePercent7Days > 0m),
            AllItemsWeek.Down => items.Where(row => row.ChangePercent7Days < 0m),
            _ => items,
        };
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
               select new AllItemsPageItemRow { State = state, Item = item, Price = referencePrice!.Price, ChangePercent7Days = referencePrice.ChangePercent7Days };
    }

    private sealed record CategoryRow(int Identifier, string Path, string Name, int ItemCount);
}
