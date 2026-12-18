using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Composition.CacheInvalidation;

/// <summary>Reads table <c>cache_invalidation_events</c> (data model section 2.6) for the cache invalidation listener.</summary>
public interface ICacheInvalidationEventReader
{
    /// <summary>The highest identifier in the table, or 0 when the table is empty.</summary>
    Task<long> ReadNewestIdentifierAsync(CancellationToken cancellationToken);

    /// <summary>At most <paramref name="maximumCount"/> events with an identifier above <paramref name="afterIdentifier"/>, ordered by identifier.</summary>
    Task<IReadOnlyList<CacheInvalidationEvent>> ReadAfterAsync(long afterIdentifier, int maximumCount, CancellationToken cancellationToken);
}
