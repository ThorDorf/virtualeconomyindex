namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>entitlements</c> table (data model section 2.5 or 2.6).</summary>
public sealed class Entitlement
{
    public long UserIdentifier { get; set; }

    public PlanName PlanName { get; set; }

    public EntitlementSourceName SourceName { get; set; }

    public long? SubscriptionIdentifier { get; set; }

    public DateTime? ValidUntilUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}
