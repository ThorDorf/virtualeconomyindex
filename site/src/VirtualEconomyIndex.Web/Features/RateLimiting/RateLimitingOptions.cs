namespace VirtualEconomyIndex.Web.Features.RateLimiting;

/// <summary>The <c>RateLimiting</c> configuration section: one <see cref="RateLimitDefinition"/> per limiter name.</summary>
public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public Dictionary<string, RateLimitDefinition> Limiters { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The definition of <paramref name="limiterName"/>; validation at start guarantees every known name has one.</summary>
    public RateLimitDefinition Get(string limiterName)
    {
        return Limiters.TryGetValue(limiterName, out var definition)
            ? definition
            : throw new InvalidOperationException($"The rate limiter '{limiterName}' has no entry {SectionName}:{limiterName} in configuration.");
    }
}
