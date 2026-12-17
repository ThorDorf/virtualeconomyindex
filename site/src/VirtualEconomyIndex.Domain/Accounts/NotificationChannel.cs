namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>notification_channels</c> table (data model section 2.5 or 2.6).</summary>
public sealed class NotificationChannel
{
    public long Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public long UserIdentifier { get; set; }

    public NotificationChannelType ChannelType { get; set; }

    public string Address { get; set; } = string.Empty;

    public bool IsVerified { get; set; }

    public bool IsEnabled { get; set; }

    public DateTime? VerifiedAtUtc { get; set; }

    public string? VerificationTokenHash { get; set; }

    public DateTime? VerificationExpiresAtUtc { get; set; }

    public byte ConsecutiveFailureCount { get; set; }

    public NotificationChannelDisabledReason? DisabledReason { get; set; }
}
