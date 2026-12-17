namespace VirtualEconomyIndex.Web.Features.RateLimiting;

/// <summary>
/// A named limiter of <see cref="RateLimitingPolicyNames"/> for limits keyed inside a handler, for example
/// <see cref="RateLimitingPolicyNames.MagicLink"/> per email address (workstream ACC).
/// </summary>
public interface IRateLimitGate
{
    /// <summary>True when one permit of <paramref name="limiterName"/> for <paramref name="partitionKey"/> was taken; false when the limit is reached.</summary>
    ValueTask<bool> TryAcquireAsync(string limiterName, string partitionKey, CancellationToken cancellationToken);
}
