using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.RateLimiting;

/// <summary>One <c>RateLimiting:&lt;Name&gt;</c> entry: a fixed window of <see cref="WindowSeconds"/> allowing <see cref="PermitLimit"/> requests.</summary>
public sealed class RateLimitDefinition
{
    [Range(1, int.MaxValue)]
    public int PermitLimit { get; set; }

    [Range(1, int.MaxValue)]
    public int WindowSeconds { get; set; }

    public TimeSpan Window => TimeSpan.FromSeconds(WindowSeconds);
}
