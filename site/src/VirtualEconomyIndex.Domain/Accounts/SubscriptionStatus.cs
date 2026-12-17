namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>Values of the <c>SubscriptionStatus</c> column, stored by name (data model section 0).</summary>
public enum SubscriptionStatus
{
    Trialing,
    Active,
    PastDue,
    Paused,
    Cancelled,
    Expired,
}
