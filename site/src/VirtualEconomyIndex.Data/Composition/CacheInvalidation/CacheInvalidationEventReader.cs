using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Composition.CacheInvalidation;

/// <summary><see cref="ICacheInvalidationEventReader"/> with one parameterised SQL statement per call, through the context.</summary>
internal sealed class CacheInvalidationEventReader(VirtualEconomyIndexDbContext context) : ICacheInvalidationEventReader
{
    public async Task<long> ReadNewestIdentifierAsync(CancellationToken cancellationToken)
    {
        var values = await context.Database
            .SqlQuery<long>($"SELECT COALESCE(MAX(identifier), 0) AS `Value` FROM cache_invalidation_events")
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        return values.Count == 0 ? 0 : values[0];
    }

    public async Task<IReadOnlyList<CacheInvalidationEvent>> ReadAfterAsync(long afterIdentifier, int maximumCount, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumCount);

        return await context.Set<CacheInvalidationEvent>()
            .FromSql($"SELECT identifier, created_at_utc, tag, purges_edge, edge_purged_at_utc FROM cache_invalidation_events WHERE identifier > {afterIdentifier} ORDER BY identifier LIMIT {maximumCount}")
            .AsNoTracking()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
