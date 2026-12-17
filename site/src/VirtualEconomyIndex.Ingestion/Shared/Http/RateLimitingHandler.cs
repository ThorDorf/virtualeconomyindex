using System.Threading.RateLimiting;

namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>
/// Innermost handler of a connector client: waits for one token of the connector's token bucket before every
/// attempt, so retries consume tokens too (data sources section 1.2 rule 3).
/// </summary>
public sealed class RateLimitingHandler(string connectorName, ConnectorRateLimiterRegistry rateLimiterRegistry) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RateLimiter rateLimiter = rateLimiterRegistry.For(connectorName);
        using RateLimitLease lease = await rateLimiter.AcquireAsync(1, cancellationToken).ConfigureAwait(false);
        if (!lease.IsAcquired)
        {
            throw new InvalidOperationException(
                $"The rate limiter of connector {connectorName} rejected the request because its queue is full.");
        }

        return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
    }
}
