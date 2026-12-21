using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Worker.Jobs.LinkGraphJob;

/// <summary>The token bucket of <c>LinkGraph:RequestsPerSecond</c>, one for the lifetime of the application.</summary>
public sealed class LinkGraphRateLimiter(IOptions<LinkGraphJobOptions> options) : IDisposable
{
    private readonly TokenBucketRateLimiter limiter = new(new TokenBucketRateLimiterOptions
    {
        TokenLimit = options.Value.RequestsPerSecond,
        TokensPerPeriod = options.Value.RequestsPerSecond,
        ReplenishmentPeriod = TimeSpan.FromSeconds(1),
        QueueLimit = int.MaxValue,
        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
        AutoReplenishment = true,
    });

    public async ValueTask WaitAsync(CancellationToken cancellationToken)
    {
        using var lease = await limiter.AcquireAsync(1, cancellationToken).ConfigureAwait(false);
    }

    public void Dispose() => limiter.Dispose();
}

/// <summary>Lets each request of the client <c>LinkGraph</c> take one token first.</summary>
public sealed class LinkGraphRateLimitHandler(LinkGraphRateLimiter rateLimiter) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        await rateLimiter.WaitAsync(cancellationToken).ConfigureAwait(false);
        return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
    }
}
