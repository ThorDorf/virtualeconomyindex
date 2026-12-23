using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Home;

/// <summary>
/// Reads the home page in at most 8 statements: the released games with their item counts, the newest two capitalisation
/// snapshots of every game, the live indexes, the daily index values of the last 90 days, the movers of the last 24 hours,
/// the top items, the latest articles and the displayed marketplaces with a current price.
/// </summary>
internal sealed class HomePageQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery,
    IOptions<HomePageQueryOptions> options,
    IOptions<FreshnessOptions> freshnessOptions,
    TimeProvider timeProvider) : IHomePageQuery
{
    internal const int SparklineDayCount = 90;
    internal const int MoversListSize = 5;
    internal const int TopItemCount = 50;

    internal const int LatestContentCount = 3;
    internal const int ChangePercentDecimals = 4;
    internal const int CapitalisationComparisonHours = 24;

    private const string CacheKey = "HomePage";

    private static readonly string ReferenceCurrencyCode = CurrencyCode.UnitedStatesDollar.Value;

    // For every game: the newest snapshot (IsLatest = 1) and the newest snapshot at least 24 hours older than it (IsLatest = 0).
    private static readonly string CapitalisationSql = $"""
        SELECT snapshot.scope_identifier AS GameIdentifier, 1 AS IsLatest, snapshot.listed_value AS ListedValue
        FROM market_capitalisation_snapshots AS snapshot
        INNER JOIN (
            SELECT scope_identifier, MAX(snapshot_at_utc) AS snapshot_at_utc
            FROM market_capitalisation_snapshots
            WHERE scope_type = 'Game'
            GROUP BY scope_identifier) AS latest
            ON snapshot.scope_type = 'Game'
            AND snapshot.scope_identifier = latest.scope_identifier
            AND snapshot.snapshot_at_utc = latest.snapshot_at_utc
        UNION ALL
        SELECT snapshot.scope_identifier AS GameIdentifier, 0 AS IsLatest, snapshot.listed_value AS ListedValue
        FROM market_capitalisation_snapshots AS snapshot
        INNER JOIN (
            SELECT older.scope_identifier, MAX(older.snapshot_at_utc) AS snapshot_at_utc
            FROM market_capitalisation_snapshots AS older
            INNER JOIN (
                SELECT scope_identifier, MAX(snapshot_at_utc) AS snapshot_at_utc
                FROM market_capitalisation_snapshots
                WHERE scope_type = 'Game'
                GROUP BY scope_identifier) AS newest
                ON older.scope_type = 'Game'
                AND older.scope_identifier = newest.scope_identifier
                AND older.snapshot_at_utc <= DATE_SUB(newest.snapshot_at_utc, INTERVAL {CapitalisationComparisonHours} HOUR)
            GROUP BY older.scope_identifier) AS previous
            ON snapshot.scope_type = 'Game'
            AND snapshot.scope_identifier = previous.scope_identifier
            AND snapshot.snapshot_at_utc = previous.snapshot_at_utc
        """;

    public async Task<HomePageReadModel> GetAsync(CancellationToken cancellationToken)
    {
        var readModel = await cachedQuery.GetOrCreateAsync(
            CacheKey,
            QueryCachePolicyNames.Home,
            [CacheTags.Home, CacheTags.PricesAll],
            ReadAsync,
            cancellationToken);

        return readModel!;
    }

    private async Task<HomePageReadModel?> ReadAsync(CancellationToken cancellationToken)
    {
        var (games, itemCount) = await ReadGamesAsync(cancellationToken);
        var indexes = await ReadIndexesAsync(cancellationToken);
        var movers = await ReadMoversAsync(cancellationToken);
        var topItems = await ReadTopItemsAsync(cancellationToken);
        var latestContent = await ReadLatestContentAsync(cancellationToken);
        var currentSinceUtc = timeProvider.GetUtcNow().UtcDateTime.AddMinutes(-freshnessOptions.Value.StaleAfterMinutes);
        var marketplaceCount = await context.Set<Marketplace>()
            .AsNoTracking()
            .CountAsync(
                marketplace => marketplace.IsDisplayed
                    && marketplace.MarketplaceType != MarketplaceType.InGameExchange && marketplace.MarketplaceType != MarketplaceType.PriceAggregator
                    && context.Set<MarketplaceListingSummary>().Any(summary =>
                        summary.MarketplaceIdentifier == marketplace.Identifier && summary.LastSeenAtUtc >= currentSinceUtc),
                cancellationToken);

        return new HomePageReadModel(
            games,
            indexes,
            ToMovers(movers, MoversDirection.Gainers),
            ToMovers(movers, MoversDirection.Losers),
            topItems,
            latestContent,
            itemCount,
            marketplaceCount);
    }

    /// <summary>The games, and the number of items compared across marketplaces: those of a game with its own currency have one exchange.</summary>
    private async Task<(IReadOnlyList<HomePageGameReadModel> Games, int ComparedItemCount)> ReadGamesAsync(CancellationToken cancellationToken)
    {
        var games = await context.Set<Game>()
            .AsNoTracking()
            .Where(game => game.IsReleased)
            .OrderBy(game => game.SortOrder)
            .ThenBy(game => game.Name)
            .Select(game => new
            {
                game.Identifier,
                game.Slug,
                game.Name,
                IsCompared = game.NativeCurrencyIdentifier == null,
                ItemCount = context.Set<Item>().Count(item => item.GameIdentifier == game.Identifier),
            })
            .ToListAsync(cancellationToken);

        var snapshots = await context.Database
            .SqlQueryRaw<HomePageCapitalisationRow>(CapitalisationSql)
            .ToListAsync(cancellationToken);

        IReadOnlyList<HomePageGameReadModel> read = games
            .Select(game =>
            {
                var latest = snapshots.FirstOrDefault(row => row.GameIdentifier == game.Identifier && row.IsLatest);
                var previous = snapshots.FirstOrDefault(row => row.GameIdentifier == game.Identifier && !row.IsLatest);
                decimal? change = latest is not null && previous is { ListedValue: not 0m }
                    ? Math.Round((latest.ListedValue - previous.ListedValue) / previous.ListedValue * 100m, ChangePercentDecimals, MidpointRounding.AwayFromZero)
                    : null;

                return new HomePageGameReadModel(game.Identifier, game.Slug, game.Name, game.ItemCount, latest?.ListedValue, change);
            })
            .ToList();
        return (read, games.Where(game => game.IsCompared).Sum(game => game.ItemCount));
    }

    private async Task<IReadOnlyList<HomePageIndexReadModel>> ReadIndexesAsync(CancellationToken cancellationToken)
    {
        var indexRows = await context.Set<MarketIndex>()
            .AsNoTracking()
            .Where(index => index.Status == IndexStatus.Live)
            .OrderBy(index => index.Slug)
            .Select(index => new { index.Identifier, index.Slug, index.Name, index.CurrentValue, index.PreviousCloseValue })
            .ToListAsync(cancellationToken);

        if (indexRows.Count == 0)
        {
            return [];
        }

        var identifiers = indexRows.Select(row => row.Identifier).ToList();
        var firstDayUtc = timeProvider.GetUtcNow().UtcDateTime.Date.AddDays(-SparklineDayCount);
        var valueRows = await context.Set<IndexValue>()
            .AsNoTracking()
            .Where(value => identifiers.Contains(value.IndexIdentifier)
                && value.Granularity == IndexValueGranularity.Daily
                && value.PeriodStartUtc >= firstDayUtc)
            .OrderBy(value => value.IndexIdentifier)
            .ThenBy(value => value.PeriodStartUtc)
            .Select(value => new { value.IndexIdentifier, value.PeriodStartUtc, value.Value })
            .ToListAsync(cancellationToken);

        return indexRows
            .Select(row => new HomePageIndexReadModel(
                row.Slug,
                row.Name,
                row.CurrentValue,
                row.PreviousCloseValue,
                row is { CurrentValue: { } current, PreviousCloseValue: { } previous and not 0m }
                    ? Math.Round((current - previous) / previous * 100m, ChangePercentDecimals, MidpointRounding.AwayFromZero)
                    : null,
                valueRows
                    .Where(value => value.IndexIdentifier == row.Identifier)
                    .TakeLast(SparklineDayCount)
                    .Select(value => new SparklinePointReadModel(DateOnly.FromDateTime(value.PeriodStartUtc), value.Value))
                    .ToList()))
            .ToList();
    }

    private async Task<List<HomePageMoverRow>> ReadMoversAsync(CancellationToken cancellationToken)
    {
        return await (
                from mover in context.Set<MoversSnapshot>().AsNoTracking()
                where mover.WindowKey == MoversWindowKeys.Hours24 && mover.Position <= MoversListSize
                join game in context.Set<Game>().AsNoTracking() on mover.GameIdentifier equals game.Identifier
                join variant in context.Set<ItemVariant>().AsNoTracking() on mover.VariantIdentifier equals variant.Identifier
                join item in context.Set<Item>().AsNoTracking() on variant.ItemIdentifier equals item.Identifier
                where game.IsReleased && game.NativeCurrencyIdentifier == null
                orderby mover.Position
                select new HomePageMoverRow
                {
                    Direction = mover.Direction,
                    Position = mover.Position,
                    GameSlug = game.Slug,
                    GameSortOrder = game.SortOrder,
                    ItemName = item.Name,
                    ItemSlug = item.Slug,
                    ImageSourceUrl = item.ImageSourceUrl,
                    VariantLabel = variant.Label,
                    VariantSlug = variant.Slug,
                    Price = mover.Price,
                    ChangePercent = mover.ChangePercent,
                    CalculatedAtUtc = mover.CalculatedAtUtc,
                    IsVariantPageServed = context.Set<PageIndexState>().Any(state =>
                        state.PageType == PageType.Variant && state.EntityIdentifier == variant.Identifier && state.State != IndexState.Hidden),
                })
            .ToListAsync(cancellationToken);
    }

    private static List<HomePageMoverReadModel> ToMovers(List<HomePageMoverRow> rows, MoversDirection direction)
    {
        var selected = rows.Where(row => row.Direction == direction);
        var ordered = direction == MoversDirection.Gainers
            ? selected.OrderByDescending(row => row.ChangePercent)
            : selected.OrderBy(row => row.ChangePercent);

        return ordered
            .ThenBy(row => row.GameSortOrder)
            .ThenBy(row => row.Position)
            .Take(MoversListSize)
            .Select((row, index) => new HomePageMoverReadModel(
                index + 1,
                row.GameSlug,
                row.ItemName,
                row.ItemSlug,
                row.VariantLabel,
                row.VariantSlug,
                new PriceReadModel(row.Price, ReferenceCurrencyCode, null, null, AsUtc(row.CalculatedAtUtc)),
                row.ChangePercent,
                row.IsVariantPageServed,
                row.ImageSourceUrl))
            .ToList();
    }

    private async Task<IReadOnlyList<HomePageTopItemReadModel>> ReadTopItemsAsync(CancellationToken cancellationToken)
    {
        var classKeys = options.Value.TopItemClassKeys;
        var minimumMarketplaces = options.Value.TopItemMinimumMarketplaces;
        var rows = await (
                from item in context.Set<Item>().AsNoTracking()
                join game in context.Set<Game>().AsNoTracking() on item.GameIdentifier equals game.Identifier
                join itemClass in context.Set<ItemClass>().AsNoTracking() on item.ItemClassIdentifier equals itemClass.Identifier
                join price in context.Set<ReferencePrice>().AsNoTracking() on item.DefaultVariantIdentifier equals (int?)price.VariantIdentifier
                where game.IsReleased && game.NativeCurrencyIdentifier == null && item.Status == ItemStatus.Active && price.Price != null
                where price.MarketplaceCount >= minimumMarketplaces && classKeys.Contains(itemClass.ClassKey)
                orderby price.ListedValue descending, item.Identifier
                select new HomePageTopItemRow
                {
                    GameSlug = game.Slug,
                    ItemName = item.Name,
                    ItemSlug = item.Slug,
                    ImageFileName = item.ImageFileName,
                    ImageSourceUrl = item.ImageSourceUrl,
                    Price = price.Price!.Value,
                    ChangePercent24Hours = price.ChangePercent24Hours,
                    ChangePercent7Days = price.ChangePercent7Days,
                    ChangePercent30Days = price.ChangePercent30Days,
                    ListedValue = price.ListedValue,
                    CalculatedAtUtc = price.CalculatedAtUtc,
                    VariantIdentifier = price.VariantIdentifier,
                    VersionLabel = item.Variants.Where(variant => variant.Identifier == item.DefaultVariantIdentifier).Select(variant => variant.Label).FirstOrDefault(),
                })
            .Take(TopItemCount)
            .ToListAsync(cancellationToken);

        return rows
            .Select((row, index) => new HomePageTopItemReadModel(
                index + 1,
                row.GameSlug,
                row.ItemName,
                row.ItemSlug,
                row.ImageFileName,
                row.ImageSourceUrl,
                new PriceReadModel(row.Price, ReferenceCurrencyCode, null, null, AsUtc(row.CalculatedAtUtc)),
                row.ChangePercent24Hours,
                row.ChangePercent7Days,
                row.ChangePercent30Days,
                row.ListedValue,
                row.VariantIdentifier,
                row.VersionLabel))
            .ToList();
    }

    private async Task<IReadOnlyList<HomePageArticleReadModel>> ReadLatestContentAsync(CancellationToken cancellationToken)
    {
        var rows = await context.Set<ContentPage>()
            .AsNoTracking()
            .Where(page => page.ContentType == ContentType.Article && !page.IsDraft)
            .OrderByDescending(page => page.PublishedOn)
            .ThenByDescending(page => page.Identifier)
            .Take(LatestContentCount)
            .Select(page => new
            {
                page.Title,
                page.UrlPath,
                Year = page.PublishedOn == null ? (int?)null : page.PublishedOn.Value.Year,
                Month = page.PublishedOn == null ? (int?)null : page.PublishedOn.Value.Month,
                Day = page.PublishedOn == null ? (int?)null : page.PublishedOn.Value.Day,
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new HomePageArticleReadModel(
                row.Title,
                row.UrlPath,
                row is { Year: { } year, Month: { } month, Day: { } day } ? new DateOnly(year, month, day) : null))
            .ToList();
    }

    private static DateTime AsUtc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
