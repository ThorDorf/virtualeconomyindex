using System.Globalization;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Data.Composition.MemoryLimit;

namespace VirtualEconomyIndex.Data.Queries;

internal sealed class CachedQuery(HybridCache hybridCache, IConfiguration configuration, MemoryLimiter memoryLimiter) : ICachedQuery
{
    public async Task<T?> GetOrCreateAsync<T>(
        string cacheKey,
        string policyName,
        IReadOnlyCollection<string> tags,
        Func<CancellationToken, Task<T?>> factory,
        CancellationToken cancellationToken)
        where T : class
    {
        ArgumentException.ThrowIfNullOrEmpty(cacheKey);
        ArgumentNullException.ThrowIfNull(tags);
        ArgumentNullException.ThrowIfNull(factory);

        var options = new HybridCacheEntryOptions
        {
            Expiration = ReadDuration(policyName),
            LocalCacheExpiration = ReadDuration(policyName),
            Flags = HybridCacheEntryFlags.DisableDistributedCache,
        };

        var isNew = false;
        var envelope = await hybridCache.GetOrCreateAsync(
            cacheKey,
            factory,
            async (factoryState, token) =>
            {
                isNew = true;
                return new CachedQueryEnvelope<T>(await factoryState(token));
            },
            options,
            tags,
            cancellationToken);

        if (isNew)
        {
            memoryLimiter.ClearUpWhenNeeded();
        }

        return envelope.Value;
    }

    private TimeSpan ReadDuration(string policyName)
    {
        var key = $"Caching:Policies:{policyName}:DurationSeconds";
        var text = configuration[key];

        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) || seconds < 1)
        {
            throw new InvalidOperationException($"The configuration key {key} is missing or is not a positive whole number.");
        }

        return TimeSpan.FromSeconds(seconds);
    }
}
