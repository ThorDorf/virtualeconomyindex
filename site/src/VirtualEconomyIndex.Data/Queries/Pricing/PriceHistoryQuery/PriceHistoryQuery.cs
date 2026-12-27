#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.SourceHistory;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>
/// Three statements at most: the item and game of the variant (cache tags and the not-found answer), the rows of the range
/// and the last row before the range. All source tables are read by their primary key prefix and range.
/// </summary>
internal sealed class PriceHistoryQuery : IPriceHistoryQuery
{
    private const string CacheKeyPrefix = "PriceHistory";
    private const string ScopeCacheKeySuffix = "Scope";
    private const string FirstDayCacheKeySuffix = "FirstDay";
    private const string AllMarketplacesKeyPart = "reference";
    private const string BucketKeyFormat = "yyyyMMddHHmm";

    private static readonly string[] NoTags = [];

    private readonly VirtualEconomyIndexDbContext context;
    private readonly ICachedQuery cachedQuery;

    public PriceHistoryQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery)
    {
        this.context = context ?? throw new ArgumentNullException(nameof(context));
        this.cachedQuery = cachedQuery ?? throw new ArgumentNullException(nameof(cachedQuery));
    }

    public async Task<PriceHistoryReadModel?> GetAsync(
        int variantIdentifier,
        short? marketplaceIdentifier,
        DateTime fromUtc,
        DateTime toUtc,
        PriceHistoryGranularity granularity,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(granularity))
        {
            throw new ArgumentOutOfRangeException(nameof(granularity), granularity, "The granularity is not defined.");
        }

        if (PriceHistoryPointBuilder.AsUtc(fromUtc) >= PriceHistoryPointBuilder.AsUtc(toUtc))
        {
            throw new ArgumentOutOfRangeException(nameof(fromUtc), fromUtc, "The start of the range must be before its end.");
        }

        DateTime firstBucketUtc = PriceHistoryPointBuilder.BucketStart(fromUtc, granularity);
        DateTime lastBucketUtc = PriceHistoryPointBuilder.BucketStart(toUtc, granularity);

        string marketplaceKeyPart = marketplaceIdentifier is { } identifier
            ? identifier.ToString(CultureInfo.InvariantCulture)
            : AllMarketplacesKeyPart;
        string cacheKey = string.Create(
            CultureInfo.InvariantCulture,
            $"{CacheKeyPrefix}:{variantIdentifier}:{marketplaceKeyPart}:{granularity}:{firstBucketUtc.ToString(BucketKeyFormat, CultureInfo.InvariantCulture)}:{lastBucketUtc.ToString(BucketKeyFormat, CultureInfo.InvariantCulture)}");

        PriceHistoryCacheScope? scope = await GetScopeAsync(variantIdentifier, cancellationToken);

        if (scope is null)
        {
            return null;
        }

        return await cachedQuery.GetOrCreateAsync(
            cacheKey,
            QueryCachePolicyNames.ItemPage,
            [CacheTags.Item(scope.ItemIdentifier), CacheTags.Prices(scope.GameIdentifier)],
            async token =>
            {
                (IReadOnlyList<PriceHistorySourceRow> rows, PriceHistorySourceRow? previousRow) =
                    await LoadRowsAsync(variantIdentifier, marketplaceIdentifier, firstBucketUtc, lastBucketUtc, granularity, token);
                return new PriceHistoryReadModel(
                    variantIdentifier,
                    marketplaceIdentifier,
                    granularity,
                    PriceHistoryPointBuilder.Build(firstBucketUtc, lastBucketUtc, granularity, rows, previousRow));
            },
            cancellationToken);
    }

    public async Task<DateOnly?> GetFirstDayAsync(int variantIdentifier, CancellationToken cancellationToken)
    {
        PriceHistoryCacheScope? scope = await GetScopeAsync(variantIdentifier, cancellationToken);
        if (scope is null)
        {
            return null;
        }

        // The days are read one part at a time, as everywhere in this class; the primary key holds them in order.
        PriceHistoryFirstDay? first = await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{variantIdentifier}:{FirstDayCacheKeySuffix}",
            QueryCachePolicyNames.ItemPage,
            [CacheTags.Item(scope.ItemIdentifier), CacheTags.Prices(scope.GameIdentifier)],
            async token =>
            {
                var day = await context.Set<ReferencePriceDaily>()
                    .AsNoTracking()
                    .Where(row => row.VariantIdentifier == variantIdentifier && row.ClosePrice != null)
                    .OrderBy(row => row.PriceDate)
                    .Select(row => new { Year = row.PriceDate.Year, Month = row.PriceDate.Month, Day = row.PriceDate.Day })
                    .FirstOrDefaultAsync(token);
                return new PriceHistoryFirstDay(day is null ? null : new DateOnly(day.Year, day.Month, day.Day));
            },
            cancellationToken);
        return first?.Day;
    }

    /// <summary>
    /// The item and game of the variant, which the tags need. The entry has no tags, because a variant never changes its item
    /// or game; null is the not-found answer.
    /// </summary>
    private async Task<PriceHistoryCacheScope?> GetScopeAsync(int variantIdentifier, CancellationToken cancellationToken) =>
        await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{variantIdentifier}:{ScopeCacheKeySuffix}",
            QueryCachePolicyNames.ItemPage,
            NoTags,
            token => LoadScopeAsync(variantIdentifier, token),
            cancellationToken);

    private async Task<PriceHistoryCacheScope?> LoadScopeAsync(int variantIdentifier, CancellationToken cancellationToken) =>
        await context.Set<ItemVariant>()
            .AsNoTracking()
            .Where(variant => variant.Identifier == variantIdentifier)
            .Select(variant => new PriceHistoryCacheScope(variant.ItemIdentifier, variant.GameIdentifier))
            .FirstOrDefaultAsync(cancellationToken);

    private Task<(IReadOnlyList<PriceHistorySourceRow> Rows, PriceHistorySourceRow? PreviousRow)> LoadRowsAsync(
        int variantIdentifier,
        short? marketplaceIdentifier,
        DateTime firstBucketUtc,
        DateTime lastBucketUtc,
        PriceHistoryGranularity granularity,
        CancellationToken cancellationToken) =>
        (marketplaceIdentifier, granularity) switch
        {
            (null, PriceHistoryGranularity.Daily) => LoadReferenceDailyAsync(variantIdentifier, firstBucketUtc, lastBucketUtc, cancellationToken),
            (null, _) => LoadReferenceHourlyAsync(variantIdentifier, firstBucketUtc, lastBucketUtc, cancellationToken),
            (short marketplace, PriceHistoryGranularity.Daily) => LoadMarketplaceDailyAsync(variantIdentifier, marketplace, firstBucketUtc, lastBucketUtc, cancellationToken),
            (short marketplace, _) => LoadMarketplaceHourlyAsync(variantIdentifier, marketplace, firstBucketUtc, lastBucketUtc, cancellationToken),
        };

    private async Task<(IReadOnlyList<PriceHistorySourceRow>, PriceHistorySourceRow?)> LoadReferenceDailyAsync(
        int variantIdentifier,
        DateTime firstBucketUtc,
        DateTime lastBucketUtc,
        CancellationToken cancellationToken)
    {
        DateOnly firstDate = DateOnly.FromDateTime(firstBucketUtc);
        DateOnly lastDate = DateOnly.FromDateTime(lastBucketUtc);
        IQueryable<ReferencePriceDaily> table = context.Set<ReferencePriceDaily>().AsNoTracking().Where(row => row.VariantIdentifier == variantIdentifier);

        var rows = await table
            .Where(row => row.PriceDate >= firstDate && row.PriceDate <= lastDate)
            .OrderBy(row => row.PriceDate)
            .Select(row => new { Year = row.PriceDate.Year, Month = row.PriceDate.Month, Day = row.PriceDate.Day, row.OpenPrice, row.HighPrice, row.LowPrice, row.ClosePrice, row.TotalQuantity, IsImported = row.HistoryBasis == HistoryBasis.Backcast })
            .ToListAsync(cancellationToken);
        var previous = await table
            .Where(row => row.PriceDate < firstDate)
            .OrderByDescending(row => row.PriceDate)
            .Select(row => new { Year = row.PriceDate.Year, Month = row.PriceDate.Month, Day = row.PriceDate.Day, row.OpenPrice, row.HighPrice, row.LowPrice, row.ClosePrice, row.TotalQuantity, IsImported = row.HistoryBasis == HistoryBasis.Backcast })
            .FirstOrDefaultAsync(cancellationToken);

        return (
            rows.Select(row => new PriceHistorySourceRow(ToUtc(row.Year, row.Month, row.Day), row.OpenPrice, row.HighPrice, row.LowPrice, row.ClosePrice, row.TotalQuantity, row.IsImported)).ToList(),
            previous is null ? null : new PriceHistorySourceRow(ToUtc(previous.Year, previous.Month, previous.Day), previous.OpenPrice, previous.HighPrice, previous.LowPrice, previous.ClosePrice, previous.TotalQuantity));
    }

    private async Task<(IReadOnlyList<PriceHistorySourceRow>, PriceHistorySourceRow?)> LoadReferenceHourlyAsync(
        int variantIdentifier,
        DateTime firstBucketUtc,
        DateTime lastBucketUtc,
        CancellationToken cancellationToken)
    {
        IQueryable<ReferencePriceHourly> table = context.Set<ReferencePriceHourly>().AsNoTracking().Where(row => row.VariantIdentifier == variantIdentifier);

        var rows = await table
            .Where(row => row.BucketStartUtc >= firstBucketUtc && row.BucketStartUtc <= lastBucketUtc)
            .OrderBy(row => row.BucketStartUtc)
            .Select(row => new { row.BucketStartUtc, row.Price, row.TotalQuantity })
            .ToListAsync(cancellationToken);
        var previous = await table
            .Where(row => row.BucketStartUtc < firstBucketUtc)
            .OrderByDescending(row => row.BucketStartUtc)
            .Select(row => new { row.BucketStartUtc, row.Price, row.TotalQuantity })
            .FirstOrDefaultAsync(cancellationToken);

        // The hourly table holds one price, used for all four values.
        return (
            rows.Select(row => new PriceHistorySourceRow(Utc(row.BucketStartUtc), row.Price, row.Price, row.Price, row.Price, row.TotalQuantity)).ToList(),
            previous is null ? null : new PriceHistorySourceRow(Utc(previous.BucketStartUtc), previous.Price, previous.Price, previous.Price, previous.Price, previous.TotalQuantity));
    }

    private async Task<(IReadOnlyList<PriceHistorySourceRow>, PriceHistorySourceRow?)> LoadMarketplaceDailyAsync(
        int variantIdentifier,
        short marketplaceIdentifier,
        DateTime firstBucketUtc,
        DateTime lastBucketUtc,
        CancellationToken cancellationToken)
    {
        DateOnly firstDate = DateOnly.FromDateTime(firstBucketUtc);
        DateOnly lastDate = DateOnly.FromDateTime(lastBucketUtc);
        IQueryable<PriceRollupDaily> table = context.Set<PriceRollupDaily>().AsNoTracking()
            .Where(row => row.VariantIdentifier == variantIdentifier && row.MarketplaceIdentifier == marketplaceIdentifier);

        var rows = await table
            .Where(row => row.BucketDate >= firstDate && row.BucketDate <= lastDate)
            .OrderBy(row => row.BucketDate)
            .Select(row => new { Year = row.BucketDate.Year, Month = row.BucketDate.Month, Day = row.BucketDate.Day, row.OpenPrice, row.HighPrice, row.LowPrice, row.ClosePrice, row.CloseQuantity })
            .ToListAsync(cancellationToken);
        var previous = await table
            .Where(row => row.BucketDate < firstDate)
            .OrderByDescending(row => row.BucketDate)
            .Select(row => new { Year = row.BucketDate.Year, Month = row.BucketDate.Month, Day = row.BucketDate.Day, row.OpenPrice, row.HighPrice, row.LowPrice, row.ClosePrice, row.CloseQuantity })
            .FirstOrDefaultAsync(cancellationToken);

        return (
            rows.Select(row => new PriceHistorySourceRow(ToUtc(row.Year, row.Month, row.Day), row.OpenPrice, row.HighPrice, row.LowPrice, row.ClosePrice, row.CloseQuantity)).ToList(),
            previous is null ? null : new PriceHistorySourceRow(ToUtc(previous.Year, previous.Month, previous.Day), previous.OpenPrice, previous.HighPrice, previous.LowPrice, previous.ClosePrice, previous.CloseQuantity));
    }

    private async Task<(IReadOnlyList<PriceHistorySourceRow>, PriceHistorySourceRow?)> LoadMarketplaceHourlyAsync(
        int variantIdentifier,
        short marketplaceIdentifier,
        DateTime firstBucketUtc,
        DateTime lastBucketUtc,
        CancellationToken cancellationToken)
    {
        IQueryable<PriceRollupHourly> table = context.Set<PriceRollupHourly>().AsNoTracking()
            .Where(row => row.VariantIdentifier == variantIdentifier && row.MarketplaceIdentifier == marketplaceIdentifier);

        var rows = await table
            .Where(row => row.BucketStartUtc >= firstBucketUtc && row.BucketStartUtc <= lastBucketUtc)
            .OrderBy(row => row.BucketStartUtc)
            .Select(row => new { row.BucketStartUtc, row.OpenPrice, row.HighPrice, row.LowPrice, row.ClosePrice, row.CloseQuantity })
            .ToListAsync(cancellationToken);
        var previous = await table
            .Where(row => row.BucketStartUtc < firstBucketUtc)
            .OrderByDescending(row => row.BucketStartUtc)
            .Select(row => new { row.BucketStartUtc, row.OpenPrice, row.HighPrice, row.LowPrice, row.ClosePrice, row.CloseQuantity })
            .FirstOrDefaultAsync(cancellationToken);

        return (
            rows.Select(row => new PriceHistorySourceRow(Utc(row.BucketStartUtc), row.OpenPrice, row.HighPrice, row.LowPrice, row.ClosePrice, row.CloseQuantity)).ToList(),
            previous is null ? null : new PriceHistorySourceRow(Utc(previous.BucketStartUtc), previous.OpenPrice, previous.HighPrice, previous.LowPrice, previous.ClosePrice, previous.CloseQuantity));
    }

    // The provider cannot read a DATE column into DateOnly in a projection, so the date arrives as three numbers.
    private static DateTime ToUtc(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Utc);

    private static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
