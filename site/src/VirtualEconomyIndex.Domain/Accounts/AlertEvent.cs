namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>alert_events</c> table (data model section 2.5 or 2.6).</summary>
public sealed class AlertEvent
{
    public long Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public long AlertIdentifier { get; set; }

    public DateTime TriggerBucketUtc { get; set; }

    public decimal ObservedValue { get; set; }

    public long? NotificationOutboxIdentifier { get; set; }
}
