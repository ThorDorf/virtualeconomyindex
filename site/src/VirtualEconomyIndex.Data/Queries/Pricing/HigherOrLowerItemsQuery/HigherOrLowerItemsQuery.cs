#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Domain.SourceHistory;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>
/// Reads the items in at most 3 statements when uncached: the game, the newest day (or first hour) with prices and its items.
/// The items of a game chosen by its trades take one more.
/// The result is cached without a price tag, because the prices of a finished day or hour do not change with a price update.
/// </summary>
internal sealed class HigherOrLowerItemsQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery) : IHigherOrLowerItemsQuery
{
    private const string CacheKeyPrefix = "HigherOrLowerItems";
    private const string FirstHourCacheKeyPrefix = "HigherOrLowerItemsOfFirstHour";
    private const string NewestPriceDateCacheKeyPrefix = "HigherOrLowerNewestPriceDate";

    public async Task<HigherOrLowerItemsReadModel?> GetAsync(HigherOrLowerItemsRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrEmpty(request.GameSlug);

        return await cachedQuery.GetOrCreateAsync(
            string.Create(
                CultureInfo.InvariantCulture,
                $"{CacheKeyPrefix}:{request.GameSlug}:{request.OldestPriceDate:yyyyMMdd}:{request.NewestPriceDate:yyyyMMdd}:{request.MinimumPrice}:{request.MinimumMarketplaceCount}:{request.MinimumQuantity}:{request.MaximumItemCount}:{TradesKey(request)}"),
            QueryCachePolicyNames.Tool,
            [],
            token => ReadAsync(request, token),
            cancellationToken);
    }

    public async Task<HigherOrLowerItemsReadModel?> GetOfFirstHourAsync(
        HigherOrLowerItemsRequest request,
        DateTime beforeHourUtc,
        int minimumItemCount,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrEmpty(request.GameSlug);

        return await cachedQuery.GetOrCreateAsync(
            string.Create(
                CultureInfo.InvariantCulture,
                $"{FirstHourCacheKeyPrefix}:{request.GameSlug}:{request.NewestPriceDate:yyyyMMdd}:{beforeHourUtc:yyyyMMddHH}:{minimumItemCount}:{request.MinimumPrice}:{request.MinimumMarketplaceCount}:{request.MinimumQuantity}:{request.MaximumItemCount}:{TradesKey(request)}"),
            QueryCachePolicyNames.Tool,
            [],
            token => ReadOfFirstHourAsync(request, beforeHourUtc, minimumItemCount, token),
            cancellationToken);
    }

    private async Task<HigherOrLowerItemsReadModel?> ReadOfFirstHourAsync(
        HigherOrLowerItemsRequest request,
        DateTime beforeHourUtc,
        int minimumItemCount,
        CancellationToken cancellationToken)
    {
        if (await ReadGameIdentifierAsync(request.GameSlug, cancellationToken) is not { } gameIdentifier)
        {
            return null;
        }

        var minimumPrice = request.MinimumPrice;
        var minimumMarketplaceCount = request.MinimumMarketplaceCount;
        var minimumQuantity = request.MinimumQuantity;
        var dayStartUtc = request.NewestPriceDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var nextDayStartUtc = dayStartUtc.AddDays(1);
        var endUtc = beforeHourUtc < nextDayStartUtc ? beforeHourUtc : nextDayStartUtc;
        var requiresPicture = request.RequiresPicture;
        var traded = await ReadTradedVariantsAsync(gameIdentifier, request.NewestPriceDate, request, cancellationToken);
        var candidates =
            from hourly in context.Set<ReferencePriceHourly>().AsNoTracking()
            where hourly.BucketStartUtc >= dayStartUtc
                && hourly.BucketStartUtc < endUtc
                && hourly.Price != null
                && hourly.Price >= minimumPrice
                && hourly.MarketplaceCount >= minimumMarketplaceCount
                && hourly.TotalQuantity >= minimumQuantity
            join item in context.Set<Item>().AsNoTracking() on (int?)hourly.VariantIdentifier equals item.DefaultVariantIdentifier
            where item.GameIdentifier == gameIdentifier
                && (!requiresPicture || (item.ImageSourceUrl != null && item.ImageSourceUrl != string.Empty))
            select new { Hourly = hourly, Item = item };

        if (traded is not null)
        {
            candidates = candidates.Where(candidate => traded.Contains(candidate.Hourly.VariantIdentifier));
        }

        var firstHour = await candidates
            .GroupBy(candidate => candidate.Hourly.BucketStartUtc)
            .Where(hour => hour.Count() >= minimumItemCount)
            .OrderBy(hour => hour.Key)
            .Select(hour => (DateTime?)hour.Key)
            .FirstOrDefaultAsync(cancellationToken);
        if (firstHour is not { } bucketStartUtc)
        {
            return null;
        }

        var items = await (
                from candidate in candidates
                where candidate.Hourly.BucketStartUtc == bucketStartUtc
                join variant in context.Set<ItemVariant>().AsNoTracking() on candidate.Hourly.VariantIdentifier equals variant.Identifier
                orderby candidate.Hourly.Price * candidate.Hourly.TotalQuantity descending, candidate.Hourly.VariantIdentifier
                select new HigherOrLowerItemReadModel(
                    candidate.Hourly.VariantIdentifier,
                    candidate.Item.Name,
                    variant.Label,
                    candidate.Item.ImageSourceUrl,
                    candidate.Hourly.Price!.Value,
                    context.Set<PageIndexState>()
                        .Where(state => state.PageType == PageType.Item
                            && state.EntityIdentifier == candidate.Item.Identifier
                            && state.State != IndexState.Hidden)
                        .Select(state => state.UrlPath)
                        .FirstOrDefault(),
                    context.Set<ItemCategory>()
                        .Where(category => category.Identifier == candidate.Item.CategoryIdentifier)
                        .Select(category => category.Path)
                        .FirstOrDefault()))
            .Take(request.MaximumItemCount)
            .ToListAsync(cancellationToken);
        return new HigherOrLowerItemsReadModel(gameIdentifier, request.NewestPriceDate, InOrderOfTrades(items, traded));
    }

    private Task<short?> ReadGameIdentifierAsync(string gameSlug, CancellationToken cancellationToken) =>
        context.Set<Game>()
            .AsNoTracking()
            .Where(game => game.Slug == gameSlug)
            .Select(game => (short?)game.Identifier)
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<HigherOrLowerItemsReadModel?> ReadAsync(HigherOrLowerItemsRequest request, CancellationToken cancellationToken)
    {
        var gameIdentifier = await ReadGameIdentifierAsync(request.GameSlug, cancellationToken);
        if (gameIdentifier is null)
        {
            return null;
        }

        var priceDate = await ReadNewestPriceDateAsync(request, cancellationToken);
        if (priceDate is null)
        {
            return null;
        }

        var traded = await ReadTradedVariantsAsync(gameIdentifier.Value, priceDate.Value, request, cancellationToken);
        var items = await ReadItemsAsync(gameIdentifier.Value, priceDate.Value, request, traded, cancellationToken);
        return new HigherOrLowerItemsReadModel(gameIdentifier.Value, priceDate.Value, InOrderOfTrades(items, traded));
    }

    private static string TradesKey(HigherOrLowerItemsRequest request) => string.Create(
        CultureInfo.InvariantCulture,
        $"{request.RequiresPicture}:{(request.Trades is { } trades ? $"{string.Join(',', trades.SourceNames)}:{trades.DayCount}:{trades.MinimumTradesPerDay}" : "listed")}");

    private static List<HigherOrLowerItemReadModel> InOrderOfTrades(List<HigherOrLowerItemReadModel> items, List<int>? traded) =>
        traded is null ? items : [.. items.OrderBy(item => traded.IndexOf(item.VariantIdentifier))];

    /// <summary>The most traded default variants before <paramref name="priceDate"/>, highest traded value first; null for a game chosen by listed value.</summary>
    private async Task<List<int>?> ReadTradedVariantsAsync(
        short gameIdentifier,
        DateOnly priceDate,
        HigherOrLowerItemsRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Trades is not { } trades)
        {
            return null;
        }

        var sourceNames = trades.SourceNames;
        var firstDate = priceDate.AddDays(-trades.DayCount);
        var minimumPrice = request.MinimumPrice;
        var minimumVolume = (long)trades.MinimumTradesPerDay * trades.DayCount;
        return await (
                from daily in context.Set<SourcePriceDaily>().AsNoTracking()
                where sourceNames.Contains(daily.SourceName)
                    && daily.PriceDate >= firstDate
                    && daily.PriceDate < priceDate
                    && daily.Volume > 0
                    && daily.PriceAmount >= minimumPrice
                join item in context.Set<Item>().AsNoTracking() on (int?)daily.VariantIdentifier equals item.DefaultVariantIdentifier
                where item.GameIdentifier == gameIdentifier
                group daily by daily.VariantIdentifier into variant
                where variant.Sum(daily => (long)daily.Volume!) >= minimumVolume
                orderby variant.Sum(daily => daily.PriceAmount * daily.Volume!.Value) descending, variant.Key
                select variant.Key)
            .Take(request.MaximumItemCount)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// The newest day with closes of any game, read once for all games: before the first own daily close every calculated close
    /// of the range has to be looked at, which takes seconds.
    /// </summary>
    private async Task<DateOnly?> ReadNewestPriceDateAsync(HigherOrLowerItemsRequest request, CancellationToken cancellationToken)
    {
        var oldest = request.OldestPriceDate;
        var newest = request.NewestPriceDate;

        // The Oracle provider cannot read a DATE column into DateOnly, so the parts are read.
        var date = await cachedQuery.GetOrCreateAsync(
            string.Create(CultureInfo.InvariantCulture, $"{NewestPriceDateCacheKeyPrefix}:{oldest:yyyyMMdd}:{newest:yyyyMMdd}"),
            QueryCachePolicyNames.Tool,
            [],
            token => context.Set<ReferencePriceDaily>()
                .AsNoTracking()
                .Where(daily => daily.PriceDate >= oldest
                    && daily.PriceDate <= newest
                    && daily.HistoryBasis == HistoryBasis.Archive
                    && daily.ClosePrice != null)
                .OrderByDescending(daily => daily.PriceDate)
                .Select(daily => new PriceDateParts(daily.PriceDate.Year, daily.PriceDate.Month, daily.PriceDate.Day))
                .FirstOrDefaultAsync(token),
            cancellationToken);
        return date is null ? null : new DateOnly(date.Year, date.Month, date.Day);
    }

    private Task<List<HigherOrLowerItemReadModel>> ReadItemsAsync(
        short gameIdentifier,
        DateOnly priceDate,
        HigherOrLowerItemsRequest request,
        List<int>? traded,
        CancellationToken cancellationToken)
    {
        var minimumPrice = request.MinimumPrice;
        var minimumMarketplaceCount = request.MinimumMarketplaceCount;
        var minimumQuantity = request.MinimumQuantity;
        var requiresPicture = request.RequiresPicture;
        IQueryable<ReferencePriceDaily> closes = context.Set<ReferencePriceDaily>().AsNoTracking();
        if (traded is not null)
        {
            closes = closes.Where(daily => traded.Contains(daily.VariantIdentifier));
        }

        // The daily rollup carries the last price of an item that is no longer for sale forward for ever. Such an item is left
        // out, unless its price disappeared after the day was over: a round does not change while people play it.
        var dayEndUtc = priceDate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        return (
                from daily in closes
                where daily.PriceDate == priceDate
                    && daily.HistoryBasis == HistoryBasis.Archive
                    && daily.ClosePrice != null
                    && daily.ClosePrice >= minimumPrice
                    && daily.MarketplaceCount >= minimumMarketplaceCount
                    && daily.TotalQuantity >= minimumQuantity
                join item in context.Set<Item>().AsNoTracking() on (int?)daily.VariantIdentifier equals item.DefaultVariantIdentifier
                join variant in context.Set<ItemVariant>().AsNoTracking() on daily.VariantIdentifier equals variant.Identifier
                join current in context.Set<ReferencePrice>().AsNoTracking() on daily.VariantIdentifier equals current.VariantIdentifier
                where (current.Price != null || current.PriceChangedAtUtc >= dayEndUtc)
                    && item.GameIdentifier == gameIdentifier
                    && (!requiresPicture || (item.ImageSourceUrl != null && item.ImageSourceUrl != string.Empty))
                orderby daily.ListedValue descending, daily.VariantIdentifier
                select new HigherOrLowerItemReadModel(
                    daily.VariantIdentifier,
                    item.Name,
                    variant.Label,
                    item.ImageSourceUrl,
                    daily.ClosePrice!.Value,
                    context.Set<PageIndexState>()
                        .Where(state => state.PageType == PageType.Item
                            && state.EntityIdentifier == item.Identifier
                            && state.State != IndexState.Hidden)
                        .Select(state => state.UrlPath)
                        .FirstOrDefault(),
                    context.Set<ItemCategory>()
                        .Where(category => category.Identifier == item.CategoryIdentifier)
                        .Select(category => category.Path)
                        .FirstOrDefault()))
            .Take(request.MaximumItemCount)
            .ToListAsync(cancellationToken);
    }

    private sealed record PriceDateParts(int Year, int Month, int Day);
}
