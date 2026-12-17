namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>notification_throttle_counters</c> table (data model section 2.5 or 2.6).</summary>
public sealed class NotificationThrottleCounter
{
    public long UserIdentifier { get; set; }

    public NotificationChannelType ChannelType { get; set; }

    public DateOnly UsageDate { get; set; }

    public int SentCount { get; set; }

    public int SuppressedCount { get; set; }

    public DateTime? SummarySentAtUtc { get; set; }
}
