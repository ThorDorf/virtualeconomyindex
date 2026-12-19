using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Data.Queries.Indexes;

/// <summary>
/// Two statements at most: the index exists (otherwise <c>null</c>) and the range of values, read by the primary key
/// <c>(index_identifier, granularity, period_start_utc)</c>.
/// </summary>
internal sealed class IndexValuesQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery) : IIndexValuesQuery
{
    private const string CacheKeyPrefix = "IndexValues";
    private const string TimeKeyFormat = "yyyyMMddHHmmss";

    public async Task<IndexValuesReadModel?> GetAsync(
        short indexIdentifier,
        DateTime fromUtc,
        DateTime toUtc,
        IndexValueGranularity granularity,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(granularity))
        {
            throw new ArgumentOutOfRangeException(nameof(granularity), granularity, "The granularity is not defined.");
        }

        DateTime from = AsUtc(fromUtc, nameof(fromUtc));
        DateTime to = AsUtc(toUtc, nameof(toUtc));
        if (from > to)
        {
            throw new ArgumentOutOfRangeException(nameof(fromUtc), fromUtc, "The start of the range must not be after its end.");
        }

        string cacheKey = string.Create(
            CultureInfo.InvariantCulture,
            $"{CacheKeyPrefix}:{indexIdentifier}:{granularity}:{from.ToString(TimeKeyFormat, CultureInfo.InvariantCulture)}:{to.ToString(TimeKeyFormat, CultureInfo.InvariantCulture)}");

        return await cachedQuery.GetOrCreateAsync(
            cacheKey,
            QueryCachePolicyNames.Index,
            [CacheTags.Index(indexIdentifier)],
            token => ReadAsync(indexIdentifier, from, to, granularity, token),
            cancellationToken);
    }

    private async Task<IndexValuesReadModel?> ReadAsync(
        short indexIdentifier,
        DateTime fromUtc,
        DateTime toUtc,
        IndexValueGranularity granularity,
        CancellationToken cancellationToken)
    {
        bool indexExists = await context.Set<MarketIndex>()
            .AsNoTracking()
            .AnyAsync(index => index.Identifier == indexIdentifier, cancellationToken);
        if (!indexExists)
        {
            return null;
        }

        var rows = await context.Set<IndexValue>()
            .AsNoTracking()
            .Where(value => value.IndexIdentifier == indexIdentifier
                && value.Granularity == granularity
                && value.PeriodStartUtc >= fromUtc
                && value.PeriodStartUtc <= toUtc)
            .OrderBy(value => value.PeriodStartUtc)
            .Select(value => new
            {
                value.PeriodStartUtc,
                value.Value,
                value.OpenValue,
                value.HighValue,
                value.LowValue,
                value.CoveragePercent,
                value.IsFinal,
            })
            .ToListAsync(cancellationToken);

        var points = rows
            .Select(row => new IndexValuePointReadModel(
                DateTime.SpecifyKind(row.PeriodStartUtc, DateTimeKind.Utc),
                row.Value,
                row.OpenValue,
                row.HighValue,
                row.LowValue,
                row.CoveragePercent,
                row.IsFinal))
            .ToList();

        return new IndexValuesReadModel(indexIdentifier, granularity, points);
    }

    private static DateTime AsUtc(DateTime value, string parameterName) => value.Kind switch
    {
        DateTimeKind.Utc or DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        _ => throw new ArgumentOutOfRangeException(parameterName, value, "The time must be Coordinated Universal Time."),
    };
}
