using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// Reads one page of an item list in at most 5 statements: the game and category (cached on their own, so the read model can
/// carry its cache tags), the category and its descendants by path prefix, the count, the page, and the sparklines of the page.
/// </summary>
/// <remarks>
/// Filtering and sorting use shared columns only. Market capitalisation is the listed value of the default variant
/// (<c>reference_prices.listed_value</c>), the only supply figure on that table.
/// </remarks>
internal sealed class ItemListQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery,
    TimeProvider timeProvider) : IItemListQuery
{
    internal const int SparklineDays = 30;

    private const string NameSeparator = " | ";
    private const string CacheKeyPrefix = "ItemList";

    /// <summary>Only the attributes of a sealed product have this field (<see cref="SealedTradingCardProduct"/>).</summary>
    private const string SealedProductPattern = "%\"sealedKind\"%";

    private const string ScopeCacheKeyPrefix = "ItemListScope";

    private static readonly string ReferenceCurrencyCode = CurrencyCode.UnitedStatesDollar.Value;

    public async Task<ItemListReadModel?> GetAsync(
        string gameSlug,
        string? categoryPath,
        ItemListFilter filter,
        ItemListSort sort,
        PagedRequest page,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentNullException.ThrowIfNull(filter);
        ArgumentNullException.ThrowIfNull(page);

        var scope = await cachedQuery.GetOrCreateAsync(
            $"{ScopeCacheKeyPrefix}:{gameSlug}:{categoryPath}",
            QueryCachePolicyNames.ItemList,
            [],
            token => ReadScopeAsync(gameSlug, categoryPath, token),
            cancellationToken);

        if (scope is null)
        {
            return null;
        }

        // Visitors can choose any price and combine the other filters in thousands of ways, so those lists are not cached.
        var chosenCount = new[] { filter.NameSubject, filter.NameFinish, filter.NameEnding, filter.VariantSlug, filter.RarityKey }.Count(value => value is not null);
        if (!filter.IsFixed && (filter.MinimumPrice is not null || filter.MaximumPrice is not null || filter.OnlyWeeklyGainers || chosenCount > 1))
        {
            return await ReadAsync(scope, filter, sort, page, cancellationToken);
        }

        var cacheKey = string.Create(
            CultureInfo.InvariantCulture,
            $"{CacheKeyPrefix}:{gameSlug}:{categoryPath}:{filter}:{sort}:{page.PageNumber}:{page.PageSize}");

        return await cachedQuery.GetOrCreateAsync(
            cacheKey,
            QueryCachePolicyNames.ItemList,
            [CacheTags.Prices(scope.GameIdentifier), CacheTags.Catalogue(scope.GameIdentifier)],
            token => ReadAsync(scope, filter, sort, page, token),
            cancellationToken);
    }

    private async Task<ItemListScope?> ReadScopeAsync(string gameSlug, string? categoryPath, CancellationToken cancellationToken)
    {
        if (categoryPath is null)
        {
            return await context.Set<Game>()
                .AsNoTracking()
                .Where(game => game.Slug == gameSlug)
                .Select(game => new ItemListScope(game.Identifier, game.Slug, game.Name, game.ShortName, null, null, null, null, null))
                .FirstOrDefaultAsync(cancellationToken);
        }

        return await (
                from category in context.Set<ItemCategory>().AsNoTracking()
                join game in context.Set<Game>().AsNoTracking() on category.GameIdentifier equals game.Identifier
                where game.Slug == gameSlug && category.Path == categoryPath
                select new ItemListScope(
                    game.Identifier,
                    game.Slug,
                    game.Name,
                    game.ShortName,
                    category.Identifier,
                    category.Path,
                    category.Name,
                    category.ParentCategory!.Path,
                    category.ParentCategory.Name))
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<ItemListReadModel?> ReadAsync(
        ItemListScope scope,
        ItemListFilter filter,
        ItemListSort sort,
        PagedRequest page,
        CancellationToken cancellationToken)
    {
        var items = await FilteredItemsAsync(scope, filter, cancellationToken);
        var totalCount = await items.CountAsync(cancellationToken);

        var rows = totalCount == 0 || page.Offset >= totalCount
            ? []
            : await Order(Project(items), sort).Skip(page.Offset).Take(page.PageSize).ToListAsync(cancellationToken);

        var sparklines = await ReadSparklinesAsync(rows, cancellationToken);

        return new ItemListReadModel(
            new ItemListGameReadModel(scope.GameIdentifier, scope.GameSlug, scope.GameName, scope.GameShortName),
            scope.CategoryPath is { } path && scope.CategoryName is { } name ? new ItemListCategoryReadModel(path, name) : null,
            BuildBreadcrumb(scope),
            rows.Select(row => ToItem(row, sparklines)).ToList(),
            totalCount);
    }

    /// <summary>The category and its descendants by path prefix (one statement), then the filtered items.</summary>
    private async Task<IQueryable<ItemListFilterRow>> FilteredItemsAsync(ItemListScope scope, ItemListFilter filter, CancellationToken cancellationToken)
    {
        var gameIdentifier = scope.GameIdentifier;
        // An item without a variant is the second record of a skin the source lists twice (DATA-8); its page is never served.
        var listed = context.Set<Item>().AsNoTracking().Where(item => item.GameIdentifier == gameIdentifier && item.DefaultVariantIdentifier != null);
        var shown = filter.VariantSlug is { } variantSlug
            ? from item in listed
              join variant in context.Set<ItemVariant>().AsNoTracking() on item.Identifier equals variant.ItemIdentifier
              where variant.Slug == variantSlug
              select new ItemListShownVariant { Item = item, VariantIdentifier = (int?)variant.Identifier }
            : listed.Select(item => new ItemListShownVariant { Item = item, VariantIdentifier = item.DefaultVariantIdentifier });
        var items =
            from row in shown
            join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                on row.VariantIdentifier equals (int?)referencePrice.VariantIdentifier into referencePrices
            from referencePrice in referencePrices.DefaultIfEmpty()
            select new ItemListFilterRow { Item = row.Item, VariantIdentifier = row.VariantIdentifier, ReferencePrice = referencePrice };

        if (scope.CategoryPath is { } categoryPath)
        {
            var prefix = categoryPath + "/";
            var categoryIdentifiers = await context.Set<ItemCategory>()
                .AsNoTracking()
                .Where(category => category.GameIdentifier == gameIdentifier
                    && (category.Path == categoryPath || category.Path.StartsWith(prefix)))
                .Select(category => (int?)category.Identifier)
                .ToListAsync(cancellationToken);

            items = items.Where(row => categoryIdentifiers.Contains(row.Item!.CategoryIdentifier));
        }

        if (filter.RarityKey is { } rarityKey)
        {
            // Only a trading card can have its rarity in the attributes; no other game writes that field.
            items = TradingCardRarity.PatternOf(rarityKey) is { } pattern
                ? items.Where(row => row.Item!.Rarity!.RarityKey == rarityKey
                    || (row.Item.Rarity == null && row.Item.Game!.EconomyType == EconomyType.TradingCards && EF.Functions.Like(row.Item.AttributesJson!, pattern)))
                : items.Where(row => row.Item!.Rarity!.RarityKey == rarityKey);
        }

        if (filter.NameSubject is { } subject)
        {
            var beforeFinish = NameSeparator + subject + " (";
            var beforeEnding = NameSeparator + subject + NameSeparator;
            items = items.Where(row => row.Item!.Name.Contains(beforeFinish) || row.Item.Name.Contains(beforeEnding));
        }

        if (filter.NameFinish is { } finish)
        {
            // A finish can be followed by more, as in "(Holo, Champion)".
            var onlyFinish = "(" + finish + ")";
            var finishAndMore = "(" + finish + ",";
            items = items.Where(row => row.Item!.Name.Contains(onlyFinish) || row.Item.Name.Contains(finishAndMore));
        }

        if (filter.NameEnding is { } ending)
        {
            var lastPart = NameSeparator + ending;
            items = items.Where(row => row.Item!.Name.EndsWith(lastPart));
        }

        if (filter.MinimumPrice is { } minimumPrice)
        {
            items = items.Where(row => row.ReferencePrice!.Price >= minimumPrice);
        }

        if (filter.MaximumPrice is { } maximumPrice)
        {
            items = items.Where(row => row.ReferencePrice!.Price <= maximumPrice);
        }

        if (filter.OnlyWeeklyGainers)
        {
            items = items.Where(row => context.Set<MoversSnapshot>().Any(mover =>
                mover.GameIdentifier == gameIdentifier
                && mover.WindowKey == MoversWindowKeys.Days7
                && mover.Direction == MoversDirection.Gainers
                && mover.VariantIdentifier == row.Item!.DefaultVariantIdentifier));
        }

        if (filter.PricedBetween is var (from, until))
        {
            items = items.Where(row => row.ReferencePrice!.Price != null && context.Set<ReferencePriceDaily>().Any(day =>
                day.VariantIdentifier == row.Item!.DefaultVariantIdentifier && day.PriceDate >= from && day.PriceDate <= until && day.ClosePrice > 0m));
        }

        if (filter.WithoutSealedProducts)
        {
            items = items.Where(row => row.Item!.AttributesJson == null || !EF.Functions.Like(row.Item.AttributesJson, SealedProductPattern));
        }

        if (filter.OnlyDearestOfCategory)
        {
            var candidates = items;
            items = items.Where(row => !candidates.Any(other => other.Item!.CategoryIdentifier == row.Item!.CategoryIdentifier
                && (other.ReferencePrice!.Price > row.ReferencePrice!.Price
                    || (other.ReferencePrice.Price == row.ReferencePrice.Price && other.Item.Identifier < row.Item.Identifier))));
        }

        return items;
    }

    private static IQueryable<ItemListItemRow> Project(IQueryable<ItemListFilterRow> items) =>
        items.Select(row => new ItemListItemRow
        {
            Name = row.Item!.Name,
            Slug = row.Item.Slug,
            ImageFileName = row.Item.ImageFileName,
            ImageSourceUrl = row.Item.ImageSourceUrl,
            RarityName = row.Item.Rarity!.Name,
            RarityColourHex = row.Item.Rarity.ColourHex,
            AttributesJson = row.Item.Game!.EconomyType == EconomyType.TradingCards ? row.Item.AttributesJson : null,
            DefaultVariantIdentifier = row.VariantIdentifier,
            ReferencePrice = row.ReferencePrice!.Price,
            CalculatedAtUtc = (DateTime?)row.ReferencePrice.CalculatedAtUtc,
            ChangePercent24Hours = row.ReferencePrice.ChangePercent24Hours,
            ChangePercent7Days = row.ReferencePrice.ChangePercent7Days,
            ChangePercent30Days = row.ReferencePrice.ChangePercent30Days,
            MarketplaceCount = (int?)row.ReferencePrice.MarketplaceCount,
            TotalQuantity = (int?)row.ReferencePrice.TotalQuantity,
            ListedValue = (decimal?)row.ReferencePrice.ListedValue,
            CategorySortOrder = (int?)row.Item.Category!.SortOrder,
        });

    /// <summary>Orders with items without a reference price last (except by name), ties by name and then slug.</summary>
    private static IOrderedQueryable<ItemListItemRow> Order(IQueryable<ItemListItemRow> rows, ItemListSort sort) => sort switch
    {
        ItemListSort.PriceAscending => rows
            .OrderBy(row => row.ReferencePrice == null).ThenBy(row => row.ReferencePrice)
            .ThenBy(row => row.Name).ThenBy(row => row.Slug),
        ItemListSort.PriceDescending => rows
            .OrderBy(row => row.ReferencePrice == null).ThenByDescending(row => row.ReferencePrice)
            .ThenBy(row => row.Name).ThenBy(row => row.Slug),
        ItemListSort.Change7DaysDescending => rows
            .OrderBy(row => row.ChangePercent7Days == null).ThenByDescending(row => row.ChangePercent7Days)
            .ThenBy(row => row.Name).ThenBy(row => row.Slug),
        ItemListSort.Change30DaysDescending => rows
            .OrderBy(row => row.ChangePercent30Days == null).ThenByDescending(row => row.ChangePercent30Days)
            .ThenBy(row => row.Name).ThenBy(row => row.Slug),
        ItemListSort.CategoryOrder => rows
            .OrderBy(row => row.CategorySortOrder == null).ThenBy(row => row.CategorySortOrder).ThenByDescending(row => row.ReferencePrice)
            .ThenBy(row => row.Name).ThenBy(row => row.Slug),
        ItemListSort.NameAscending => rows
            .OrderBy(row => row.Name).ThenBy(row => row.Slug),
        ItemListSort.MarketCapitalisationDescending => rows
            .OrderBy(row => row.ReferencePrice == null).ThenByDescending(row => row.ListedValue)
            .ThenBy(row => row.Name).ThenBy(row => row.Slug),
        _ => throw new ArgumentOutOfRangeException(nameof(sort), sort, "Unknown item list sort."),
    };

    /// <summary>The last <see cref="SparklineDays"/> daily closes of each default variant of the page, by primary key.</summary>
    private async Task<Dictionary<int, List<SparklinePointReadModel>>> ReadSparklinesAsync(
        List<ItemListItemRow> rows,
        CancellationToken cancellationToken)
    {
        var variantIdentifiers = rows
            .Where(row => row.DefaultVariantIdentifier.HasValue)
            .Select(row => row.DefaultVariantIdentifier!.Value)
            .Distinct()
            .ToList();

        var sparklines = new Dictionary<int, List<SparklinePointReadModel>>();
        if (variantIdentifiers.Count == 0)
        {
            return sparklines;
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var firstDate = today.AddDays(1 - SparklineDays);

        var points = await context.Set<ReferencePriceDaily>()
            .AsNoTracking()
            .Where(daily => variantIdentifiers.Contains(daily.VariantIdentifier)
                && daily.ClosePrice != null
                && daily.PriceDate >= firstDate)
            .OrderBy(daily => daily.VariantIdentifier)
            .ThenBy(daily => daily.PriceDate)
            .Select(daily => new ItemListSparklineRow
            {
                VariantIdentifier = daily.VariantIdentifier,
                Year = daily.PriceDate.Year,
                Month = daily.PriceDate.Month,
                Day = daily.PriceDate.Day,
                ClosePrice = daily.ClosePrice!.Value,
            })
            .ToListAsync(cancellationToken);

        foreach (var point in points)
        {
            if (!sparklines.TryGetValue(point.VariantIdentifier, out var list))
            {
                list = [];
                sparklines[point.VariantIdentifier] = list;
            }

            list.Add(new SparklinePointReadModel(new DateOnly(point.Year, point.Month, point.Day), point.ClosePrice));
        }

        return sparklines;
    }

    private static ItemListItemReadModel ToItem(ItemListItemRow row, Dictionary<int, List<SparklinePointReadModel>> sparklines)
    {
        var hasReferencePrice = row is { ReferencePrice: not null, CalculatedAtUtc: not null };
        PriceReadModel? referencePrice = row is { ReferencePrice: { } amount, CalculatedAtUtc: { } calculatedAtUtc }
            ? new PriceReadModel(amount, ReferenceCurrencyCode, null, null, DateTime.SpecifyKind(calculatedAtUtc, DateTimeKind.Utc))
            : null;

        IReadOnlyList<SparklinePointReadModel> sparkline =
            row.DefaultVariantIdentifier is { } variantIdentifier && sparklines.TryGetValue(variantIdentifier, out var points)
                ? points
                : [];

        return new ItemListItemReadModel(
            row.Name,
            row.Slug,
            row.ImageFileName,
            row.ImageSourceUrl,
            row.RarityName,
            row.RarityColourHex,
            referencePrice,
            row.ChangePercent24Hours,
            row.ChangePercent7Days,
            row.ChangePercent30Days,
            hasReferencePrice ? row.MarketplaceCount ?? 0 : 0,
            hasReferencePrice ? row.TotalQuantity ?? 0 : 0,
            hasReferencePrice ? row.ListedValue ?? 0m : 0m,
            sparkline)
        {
            AttributesJson = row.AttributesJson,
        };
    }

    /// <summary>Game, then the parent category, then the category (search playbook section 6.3); "Home" is interface text (TECH-12).</summary>
    private static List<BreadcrumbEntryReadModel> BuildBreadcrumb(ItemListScope scope)
    {
        var gamePath = $"/{scope.GameSlug}/";
        var breadcrumb = new List<BreadcrumbEntryReadModel> { new(scope.GameName, gamePath) };

        if (scope is { ParentCategoryName: { } parentName, ParentCategoryPath: { } parentPath })
        {
            breadcrumb.Add(new BreadcrumbEntryReadModel(parentName, $"{gamePath}{parentPath}/"));
        }

        if (scope is { CategoryName: { } categoryName, CategoryPath: { } categoryPath })
        {
            breadcrumb.Add(new BreadcrumbEntryReadModel(categoryName, $"{gamePath}{categoryPath}/"));
        }

        return breadcrumb;
    }

    private sealed class ItemListShownVariant
    {
        public Item? Item { get; init; }

        public int? VariantIdentifier { get; init; }
    }

    private sealed class ItemListFilterRow
    {
        public Item? Item { get; init; }

        public int? VariantIdentifier { get; init; }

        public ReferencePrice? ReferencePrice { get; init; }
    }
}
