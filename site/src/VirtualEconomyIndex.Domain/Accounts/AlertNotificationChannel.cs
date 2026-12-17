namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>alert_notification_channels</c> table (data model section 2.5 or 2.6).</summary>
public sealed class AlertNotificationChannel
{
    public long AlertIdentifier { get; set; }

    public long NotificationChannelIdentifier { get; set; }

    public NotificationChannel? NotificationChannel { get; set; }
}
