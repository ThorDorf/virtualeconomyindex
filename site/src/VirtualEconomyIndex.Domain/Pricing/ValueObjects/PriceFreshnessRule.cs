namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>Classifies a price by the age of its last confirmation (product specification section 2.3).</summary>
public sealed record PriceFreshnessRule(TimeSpan CurrentMaximumAge, TimeSpan ExpiredAge)
{
    public PriceFreshness Classify(DateTime lastSeenAtUtc, DateTime nowUtc)
    {
        TimeSpan age = nowUtc - lastSeenAtUtc;

        if (age <= CurrentMaximumAge)
        {
            return PriceFreshness.Current;
        }

        return age <= ExpiredAge ? PriceFreshness.Stale : PriceFreshness.Expired;
    }
}
