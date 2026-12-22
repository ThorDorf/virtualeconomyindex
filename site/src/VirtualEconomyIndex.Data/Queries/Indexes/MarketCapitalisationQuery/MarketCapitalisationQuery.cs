using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Indexes;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Indexes;
#pragma warning restore IDE0130

/// <summary>
/// Reads the snapshots in at most 2 statements: the rows of the range by the primary key
/// <c>(scope_type, scope_identifier, snapshot_at_utc)</c>, and, only when that range is empty, one existence check of the scope.
/// </summary>
internal sealed class MarketCapitalisationQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery) : IMarketCapitalisationQuery
{
    private const string CacheKeyPrefix = "MarketCapitalisation";

    public Task<MarketCapitalisationReadModel?> GetAsync(
        CapitalisationScopeType scopeType,
        int scopeIdentifier,
        DateTime fromUtc,
        DateTime toUtc,
        bool dailyClosesOnly,
        CancellationToken cancellationToken)
    {
        var cacheKey = string.Join(
            ':',
            CacheKeyPrefix,
            scopeType.ToString(),
            scopeIdentifier.ToString(CultureInfo.InvariantCulture),
            fromUtc.ToString("O", CultureInfo.InvariantCulture),
            toUtc.ToString("O", CultureInfo.InvariantCulture),
            dailyClosesOnly.ToString(CultureInfo.InvariantCulture));

        return cachedQuery.GetOrCreateAsync(
            cacheKey,
            QueryCachePolicyNames.GameHub,
            TagsFor(scopeType, scopeIdentifier),
            token => ReadAsync(scopeType, scopeIdentifier, fromUtc, toUtc, dailyClosesOnly, token),
            cancellationToken);
    }

    private static IReadOnlyCollection<string> TagsFor(CapitalisationScopeType scopeType, int scopeIdentifier)
    {
        if (scopeType == CapitalisationScopeType.Game && scopeIdentifier is >= short.MinValue and <= short.MaxValue)
        {
            return [CacheTags.Prices((short)scopeIdentifier)];
        }

        return [CacheTags.PricesAll];
    }

    private async Task<MarketCapitalisationReadModel?> ReadAsync(
        CapitalisationScopeType scopeType,
        int scopeIdentifier,
        DateTime fromUtc,
        DateTime toUtc,
        bool dailyClosesOnly,
        CancellationToken cancellationToken)
    {
        // Statement 1: the rows of the range, by the primary key. A snapshot without any price is no value of zero.
        var rows = await context.Set<MarketCapitalisationSnapshot>()
            .AsNoTracking()
            .Where(snapshot => snapshot.ScopeType == scopeType
                && snapshot.ScopeIdentifier == scopeIdentifier
                && snapshot.PricedVariantCount > 0
                && snapshot.SnapshotAtUtc >= fromUtc
                && snapshot.SnapshotAtUtc <= toUtc
                && (!dailyClosesOnly || snapshot.IsDailyClose))
            .OrderBy(snapshot => snapshot.SnapshotAtUtc)
            .Select(snapshot => new
            {
                snapshot.SnapshotAtUtc,
                snapshot.IsDailyClose,
                snapshot.ListedValue,
                snapshot.EstimatedCapitalisation,
                snapshot.VariantCount,
                snapshot.PricedVariantCount,
            })
            .ToListAsync(cancellationToken);

        // Statement 2, only for an empty range: distinguishes "no snapshot in the range" (empty list) from "no snapshot at all" (null).
        if (rows.Count == 0
            && !await context.Set<MarketCapitalisationSnapshot>()
                .AsNoTracking()
                .AnyAsync(snapshot => snapshot.ScopeType == scopeType && snapshot.ScopeIdentifier == scopeIdentifier, cancellationToken))
        {
            return null;
        }

        var points = rows
            .Select(row => new MarketCapitalisationPointReadModel(
                row.SnapshotAtUtc,
                row.IsDailyClose,
                row.ListedValue,
                row.EstimatedCapitalisation,
                row.VariantCount,
                row.PricedVariantCount))
            .ToList();

        return new MarketCapitalisationReadModel(scopeType, scopeIdentifier, points);
    }
}
