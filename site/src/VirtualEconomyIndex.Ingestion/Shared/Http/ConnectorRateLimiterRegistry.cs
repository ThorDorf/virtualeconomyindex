using System.Collections.Concurrent;
using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>
/// One <see cref="TokenBucketRateLimiter"/> per connector for the lifetime of the application, so the limit holds
/// across the short-lived handler instances that <see cref="IHttpClientFactory"/> creates.
/// </summary>
public sealed class ConnectorRateLimiterRegistry(
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptions<IngestionOptions> ingestionOptions) : IDisposable
{
    private readonly ConcurrentDictionary<string, Lazy<TokenBucketRateLimiter>> limiters = new(StringComparer.Ordinal);

    public RateLimiter For(string connectorName)
    {
        ArgumentNullException.ThrowIfNull(connectorName);
        return limiters.GetOrAdd(
            connectorName,
            name => new Lazy<TokenBucketRateLimiter>(() => Create(name), LazyThreadSafetyMode.ExecutionAndPublication)).Value;
    }

    public void Dispose()
    {
        foreach (Lazy<TokenBucketRateLimiter> limiter in limiters.Values)
        {
            if (limiter.IsValueCreated)
            {
                limiter.Value.Dispose();
            }
        }

        limiters.Clear();
    }

    private TokenBucketRateLimiter Create(string connectorName)
    {
        ConnectorRateLimitOptions rateLimit = connectorOptions.Get(connectorName).RateLimit;
        return new TokenBucketRateLimiter(new TokenBucketRateLimiterOptions
        {
            TokenLimit = rateLimit.TokenLimit,
            TokensPerPeriod = rateLimit.TokensPerPeriod,
            ReplenishmentPeriod = TimeSpan.FromSeconds(rateLimit.PeriodSeconds),
            QueueLimit = ingestionOptions.Value.RateLimiterQueueLimit,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            AutoReplenishment = true,
        });
    }
}
