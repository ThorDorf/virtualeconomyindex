namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>newsletter_subscriptions</c> table (data model section 2.5 or 2.6).</summary>
public sealed class NewsletterSubscription
{
    public long Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public string Email { get; set; } = string.Empty;

    public string NormalizedEmail { get; set; } = string.Empty;

    public long? UserIdentifier { get; set; }

    public NewsletterListName ListName { get; set; }

    public long? NotificationChannelIdentifier { get; set; }

    public NewsletterSubscriptionStatus Status { get; set; }

    public NewsletterSourceName SourceName { get; set; }

    public string ConsentTextVersion { get; set; } = string.Empty;

    public string? ConfirmationTokenHash { get; set; }

    public DateTime? ConfirmationSentAtUtc { get; set; }

    public DateTime? ConfirmedAtUtc { get; set; }

    public DateTime? UnsubscribedAtUtc { get; set; }

    public string UnsubscribeTokenHash { get; set; } = string.Empty;

    public DateTime? LastClickedAtUtc { get; set; }

    public byte ReEngagementEmailCount { get; set; }
}
