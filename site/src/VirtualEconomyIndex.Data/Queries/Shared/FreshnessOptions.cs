using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries;

/// <summary>The <c>Freshness</c> configuration section (architecture section 8, PROD-5), in minutes.</summary>
public sealed class FreshnessOptions
{
    public const string SectionName = "Freshness";

    public int AgeingAfterMinutes { get; set; }

    public int StaleAfterMinutes { get; set; }

    public int ExpiredAfterMinutes { get; set; }

    /// <summary><c>Freshness:ReportExpiredAfterMinutes</c>: a price a player reported longer ago is not shown, however lately it was read.</summary>
    public int ReportExpiredAfterMinutes { get; set; } = 1560;

    /// <summary>True when the three limits are positive and strictly ascending.</summary>
    public bool IsValid() =>
        AgeingAfterMinutes > 0 && AgeingAfterMinutes < StaleAfterMinutes && StaleAfterMinutes < ExpiredAfterMinutes;

    /// <summary>The rule built from the stale and expired limits.</summary>
    public PriceFreshnessRule ToRule() =>
        new(TimeSpan.FromMinutes(StaleAfterMinutes), TimeSpan.FromMinutes(ExpiredAfterMinutes));
}
