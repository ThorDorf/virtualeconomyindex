namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>Values of the <c>NewsletterSubscriptionStatus</c> column, stored by name (data model section 0).</summary>
public enum NewsletterSubscriptionStatus
{
    PendingConfirmation,
    Confirmed,
    Unsubscribed,
    Bounced,
}
