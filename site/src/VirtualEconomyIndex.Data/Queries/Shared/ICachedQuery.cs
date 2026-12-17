namespace VirtualEconomyIndex.Data.Queries;

/// <summary>Wraps a read-model query in the in-memory cache (architecture section 3.2).</summary>
public interface ICachedQuery
{
    /// <summary>
    /// Returns the cached result for <paramref name="cacheKey"/>, or runs <paramref name="factory"/> and caches its result,
    /// including a <c>null</c> result, for the duration of <c>Caching:Policies:&lt;policyName&gt;:DurationSeconds</c>.
    /// </summary>
    Task<T?> GetOrCreateAsync<T>(
        string cacheKey,
        string policyName,
        IReadOnlyCollection<string> tags,
        Func<CancellationToken, Task<T?>> factory,
        CancellationToken cancellationToken)
        where T : class;
}
