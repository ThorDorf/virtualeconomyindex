using VirtualEconomyIndex.Data.Composition.CacheInvalidation;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Tests.Composition.CacheInvalidation;

/// <summary>An event table in memory that can be told to fail, and counts how often it is read.</summary>
internal sealed class InMemoryCacheInvalidationEventReader : ICacheInvalidationEventReader
{
    private readonly List<CacheInvalidationEvent> events = [];

    public bool Fails { get; set; }

    public int PageReadCount { get; private set; }

    public void Insert(params string[] tags)
    {
        foreach (var tag in tags)
        {
            events.Add(new CacheInvalidationEvent
            {
                Identifier = events.Count + 1,
                CreatedAtUtc = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                Tag = tag,
            });
        }
    }

    public Task<long> ReadNewestIdentifierAsync(CancellationToken cancellationToken)
    {
        ThrowWhenFailing();
        return Task.FromResult(events.Count == 0 ? 0L : events[^1].Identifier);
    }

    public Task<IReadOnlyList<CacheInvalidationEvent>> ReadAfterAsync(long afterIdentifier, int maximumCount, CancellationToken cancellationToken)
    {
        ThrowWhenFailing();
        PageReadCount++;
        IReadOnlyList<CacheInvalidationEvent> page = events
            .Where(invalidation => invalidation.Identifier > afterIdentifier)
            .OrderBy(invalidation => invalidation.Identifier)
            .Take(maximumCount)
            .ToList();
        return Task.FromResult(page);
    }

    private void ThrowWhenFailing()
    {
        if (Fails)
        {
            throw new InvalidOperationException("The database is not reachable (test).");
        }
    }
}
