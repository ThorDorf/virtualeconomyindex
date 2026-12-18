namespace VirtualEconomyIndex.Worker.CacheInvalidation;

/// <summary>
/// Records that cache tags changed, so the in-process listener evicts them (architecture sections 3.3 and 3.4). Jobs call
/// this instead of writing to <c>cache_invalidation_events</c> themselves.
/// </summary>
public interface ICacheInvalidationEventWriter
{
    /// <summary>
    /// Inserts one row per distinct tag, all in one statement. Duplicate tags collapse into one row. An empty collection writes
    /// nothing. Throws <see cref="ArgumentException"/> when a tag is empty or longer than 100 characters.
    /// </summary>
    Task WriteAsync(IReadOnlyCollection<string> tags, bool purgesEdge, CancellationToken cancellationToken);
}
