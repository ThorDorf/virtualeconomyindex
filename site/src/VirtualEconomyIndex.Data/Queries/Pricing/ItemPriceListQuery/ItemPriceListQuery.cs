#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.SourceHistory;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>
/// Four statements when uncached: the game, the last day with trades, the items with what is traded per day, and their closes of
/// the change window, a year for most games. The value traded is measured as the index rule <c>TradedValue</c> does it (EXP-010): a day without trades counts as
/// nothing traded.
/// </summary>
internal sealed class ItemPriceListQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery,
    TimeProvider timeProvider) : IItemPriceListQuery
{
    private const string CacheKeyPrefix = "ItemPriceList";
    private const string GameCacheKeyPrefix = "ItemPriceListGame";
    private const int MonthDays = 30;

    public async Task<ItemPriceListReadModel?> GetAsync(ItemPriceListRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var game = await cachedQuery.GetOrCreateAsync(
            $"{GameCacheKeyPrefix}:{request.GameSlug}",
            QueryCachePolicyNames.ItemList,
            [],
            token => context.Set<Game>()
                .AsNoTracking()
                .Where(candidate => candidate.Slug == request.GameSlug)
                .Select(candidate => new ItemPriceListGame(candidate.Identifier, candidate.Name))
                .FirstOrDefaultAsync(token),
            cancellationToken);

        return game is null
            ? null
            : await cachedQuery.GetOrCreateAsync(
                // The daily data changes once a day, so a change of the current prices does not evict the list.
                $"{CacheKeyPrefix}:{request.GameSlug}:{request.ListSlug}",
                QueryCachePolicyNames.Editorial,
                [CacheTags.Catalogue(game.Identifier)],
                token => ReadAsync(game, request, token),
                cancellationToken);
    }

    /// <summary>The close nearest to <paramref name="date"/>, at most <paramref name="toleranceDays"/> away; the earlier of two equally near.</summary>
    private static ItemPriceListCloseReadModel? CloseNear(IReadOnlyList<ItemPriceListCloseReadModel> closes, DateOnly date, int toleranceDays) => closes
        .Where(close => Math.Abs(close.Date.DayNumber - date.DayNumber) <= toleranceDays)
        .OrderBy(close => Math.Abs(close.Date.DayNumber - date.DayNumber))
        .ThenBy(close => close.Date)
        .FirstOrDefault();

    private async Task<ItemPriceListReadModel?> ReadAsync(ItemPriceListGame game, ItemPriceListRequest request, CancellationToken cancellationToken)
    {
        var items = await ReadItemsAsync(game, request, await ReadLastTradesDateAsync(request, cancellationToken), cancellationToken);

        // The source tells the trades of a day later than the prices, so the closes run on to yesterday.
        var lastDate = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime).AddDays(-1);
        var closes = await ReadClosesAsync(
            items.Select(item => item.VariantIdentifier).ToList(),
            lastDate.AddDays(-request.ChangeWindowDays - request.ChangeToleranceDays),
            lastDate,
            cancellationToken);

        var rows = items
            .Select(item => BuildRow(item, closes[item.VariantIdentifier].ToList(), lastDate, request.ChangeWindowDays, request.ChangeToleranceDays))
            .OfType<ItemPriceListRowReadModel>()
            .ToList();

        // A long list keeps the closes of the rows in the chart only, so that it stays small in the cache. Named items are few and
        // any of them can lead the page.
        if (request.ItemNames.Count == 0)
        {
            var charted = rows.Where(row => row.PriceBeforeWindow is not null).Take(request.ChartItemCount).ToHashSet();
            rows = rows.Select(row => charted.Contains(row) ? row : row with { Closes = [] }).ToList();
        }

        return new ItemPriceListReadModel(game.Identifier, game.Name, lastDate, rows)
        {
            TotalDailyValue = request.ItemNames.Count == 0 && items.Count > 0 ? items[0].TotalDailyValue : null,
            TotalItemCount = request.ItemNames.Count == 0 && items.Count > 0 ? items[0].TotalItemCount : 0,
        };
    }

    private static ItemPriceListRowReadModel? BuildRow(
        ItemPriceListItemRow item,
        List<ItemPriceListCloseReadModel> closes,
        DateOnly lastDate,
        int windowDays,
        int toleranceDays)
    {
        if (closes.Count == 0 || closes[^1].Date < lastDate.AddDays(-toleranceDays))
        {
            return null;
        }

        var latest = closes[^1];
        var beforeWindow = CloseNear(closes, latest.Date.AddDays(-windowDays), toleranceDays);
        var recentCloses = closes.Where(close => close.Date >= latest.Date.AddDays(-MonthDays)).ToList();
        return new ItemPriceListRowReadModel(
            item.Name,
            item.UrlPath,
            latest.Price,
            CloseNear(closes, latest.Date.AddDays(-MonthDays), toleranceDays)?.Price,
            beforeWindow?.Price,
            item.DailyVolume,
            item.DailyValue,
            beforeWindow is null ? [] : [.. closes.Where(close => close.Date >= beforeWindow.Date)])
        {
            ImageSourceUrl = item.ImageSourceUrl,
            MonthCloses = [.. recentCloses.Select(close => close.Price)],
            RecentCloses = recentCloses,
        };
    }

    /// <summary>The last day before today with trades, so that a list does not shrink while a day is still missing; yesterday when there is none.</summary>
    private async Task<DateOnly> ReadLastTradesDateAsync(ItemPriceListRequest request, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var firstDate = today.AddDays(-request.VolumeWindowDays);
        var last = await context.Set<SourcePriceDaily>()
            .AsNoTracking()
            .Where(daily => request.VolumeSourceNames.Contains(daily.SourceName) && daily.PriceDate < today && daily.PriceDate >= firstDate)
            .OrderByDescending(daily => daily.PriceDate)
            .Select(daily => new { daily.PriceDate.Year, daily.PriceDate.Month, daily.PriceDate.Day })
            .FirstOrDefaultAsync(cancellationToken);
        return last is null ? today.AddDays(-1) : new DateOnly(last.Year, last.Month, last.Day);
    }

    private async Task<List<ItemPriceListItemRow>> ReadItemsAsync(
        ItemPriceListGame game,
        ItemPriceListRequest request,
        DateOnly lastDate,
        CancellationToken cancellationToken)
    {
        var parameters = new List<object>
        {
            game.Identifier,
            request.VolumeWindowDays,
            lastDate.AddDays(1 - request.VolumeWindowDays).ToDateTime(TimeOnly.MinValue),
            lastDate.ToDateTime(TimeOnly.MinValue),
            request.MaximumItems,
            request.MinimumTradedDays,
        };
        var sources = AddParameters(parameters, request.VolumeSourceNames);

        // Named items are few, so only their trades are read.
        var names = request.ItemNames.Count == 0 ? null : AddParameters(parameters, request.ItemNames);
        var filter = names is null ? "traded.traded_days >= {5}" : $"item.name IN ({names})";
        var tradesFilter = names is null
            ? string.Empty
            : $"AND daily.variant_identifier IN (SELECT named.default_variant_identifier FROM items AS named WHERE named.game_identifier = {{0}} AND named.name IN ({names}))";

        // The text holds only fixed SQL and generated parameter numbers.
        var statement = $$"""
            SELECT item.default_variant_identifier AS VariantIdentifier, item.name AS Name, item.image_source_url AS ImageSourceUrl, state.url_path AS UrlPath,
                IF(traded.traded_days >= {5}, traded.traded_volume / {1}, NULL) AS DailyVolume,
                IF(traded.traded_days >= {5}, traded.traded_value / {1}, NULL) AS DailyValue,
                SUM(traded.traded_value) OVER () / {1} AS TotalDailyValue, CAST(COUNT(*) OVER () AS SIGNED) AS TotalItemCount
            FROM items AS item
            LEFT JOIN (
                SELECT day.variant_identifier, SUM(day.volume) AS traded_volume, SUM(day.traded_value) AS traded_value, COUNT(*) AS traded_days
                FROM (
                    SELECT daily.variant_identifier, daily.price_date, MAX(daily.volume) AS volume, MAX(daily.price_amount * daily.volume) AS traded_value
                    FROM source_price_daily AS daily
                    WHERE daily.source_name IN ({{sources}}) AND daily.price_date BETWEEN {2} AND {3} AND daily.volume > 0 AND daily.price_amount > 0 {{tradesFilter}}
                    GROUP BY daily.variant_identifier, daily.price_date
                ) AS day
                GROUP BY day.variant_identifier
            ) AS traded ON traded.variant_identifier = item.default_variant_identifier
            LEFT JOIN page_index_states AS state
                ON state.page_type = 'Item' AND state.entity_identifier = item.identifier AND state.state <> 'Hidden'
            WHERE item.game_identifier = {0} AND item.default_variant_identifier IS NOT NULL AND {{filter}}
            ORDER BY DailyValue DESC, item.identifier
            LIMIT {4}
            """;
        return await context.Database.SqlQueryRaw<ItemPriceListItemRow>(statement, [.. parameters]).ToListAsync(cancellationToken);
    }

    private static string AddParameters(List<object> parameters, IReadOnlyList<string> values)
    {
        var first = parameters.Count;
        parameters.AddRange(values);
        return string.Join(", ", values.Select((_, position) => "{" + (first + position).ToString(CultureInfo.InvariantCulture) + "}"));
    }

    private async Task<ILookup<int, ItemPriceListCloseReadModel>> ReadClosesAsync(
        List<int> variantIdentifiers,
        DateOnly firstDate,
        DateOnly lastDate,
        CancellationToken cancellationToken)
    {
        // The provider cannot read a DATE column into DateOnly in a projection, so the date arrives as three numbers.
        var rows = await context.Set<ReferencePriceDaily>()
            .AsNoTracking()
            .Where(daily => variantIdentifiers.Contains(daily.VariantIdentifier)
                && daily.PriceDate >= firstDate && daily.PriceDate <= lastDate && daily.ClosePrice > 0)
            .OrderBy(daily => daily.VariantIdentifier)
            .ThenBy(daily => daily.PriceDate)
            .Select(daily => new { daily.VariantIdentifier, daily.PriceDate.Year, daily.PriceDate.Month, daily.PriceDate.Day, Price = daily.ClosePrice!.Value })
            .ToListAsync(cancellationToken);
        return rows.ToLookup(row => row.VariantIdentifier, row => new ItemPriceListCloseReadModel(new DateOnly(row.Year, row.Month, row.Day), row.Price));
    }
}
