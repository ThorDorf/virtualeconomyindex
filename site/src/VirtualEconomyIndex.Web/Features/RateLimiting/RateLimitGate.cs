using System.Collections.Concurrent;
using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.RateLimiting;

/// <summary>
/// <see cref="IRateLimitGate"/> with one partitioned fixed-window limiter per limiter name, using the
/// <c>RateLimiting:&lt;Name&gt;</c> limits. Its budgets are separate from the request policies of the same name.
/// </summary>
public sealed class RateLimitGate(IOptions<RateLimitingOptions> rateLimitingOptions) : IRateLimitGate, IDisposable
{
    private readonly ConcurrentDictionary<string, PartitionedRateLimiter<string>> limiters = new(StringComparer.Ordinal);

    public async ValueTask<bool> TryAcquireAsync(string limiterName, string partitionKey, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(limiterName);
        ArgumentNullException.ThrowIfNull(partitionKey);

        if (!RateLimitingPolicyNames.All.Contains(limiterName, StringComparer.Ordinal))
        {
            throw new ArgumentException($"'{limiterName}' is not a name of {nameof(RateLimitingPolicyNames)}.", nameof(limiterName));
        }

        var limiter = limiters.GetOrAdd(limiterName, CreateLimiter);
        using var lease = await limiter.AcquireAsync(partitionKey, 1, cancellationToken).ConfigureAwait(false);
        return lease.IsAcquired;
    }

    public void Dispose()
    {
        foreach (var limiter in limiters.Values)
        {
            limiter.Dispose();
        }

        limiters.Clear();
    }

    private PartitionedRateLimiter<string> CreateLimiter(string limiterName)
    {
        var definition = rateLimitingOptions.Value.Get(limiterName);
        return PartitionedRateLimiter.Create<string, string>(
            key => RateLimitPartition.GetFixedWindowLimiter(key, _ => RateLimiterOptionsSetup.CreateWindow(definition)),
            StringComparer.Ordinal);
    }
}
