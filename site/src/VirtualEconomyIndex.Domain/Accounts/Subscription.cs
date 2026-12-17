namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>subscriptions</c> table (data model section 2.5 or 2.6).</summary>
public sealed class Subscription
{
    public long Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public long? UserIdentifier { get; set; }

    public string ProviderName { get; set; } = string.Empty;

    public string ProviderCustomerIdentifier { get; set; } = string.Empty;

    public string ProviderSubscriptionIdentifier { get; set; } = string.Empty;

    public PlanName PlanName { get; set; }

    public BillingPeriod BillingPeriod { get; set; }

    public SubscriptionStatus Status { get; set; }

    public string CurrencyCode { get; set; } = string.Empty;

    public DateTime CurrentPeriodEndsAtUtc { get; set; }

    public bool CancelsAtPeriodEnd { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}
