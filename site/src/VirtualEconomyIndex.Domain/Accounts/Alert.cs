namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>alerts</c> table (data model section 2.5 or 2.6).</summary>
public sealed class Alert
{
    public long Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public long UserIdentifier { get; set; }

    public int? VariantIdentifier { get; set; }

    public short? IndexIdentifier { get; set; }

    public AlertPriceBasis PriceBasis { get; set; }

    public short? MarketplaceIdentifier { get; set; }

    public AlertConditionType ConditionType { get; set; }

    public decimal? ThresholdValue { get; set; }

    public string? WindowKey { get; set; }

    public bool IsRepeating { get; set; }

    public int CooldownMinutes { get; set; }

    public bool IsEnabled { get; set; }

    public AlertState State { get; set; }

    public AlertPauseReason? PauseReason { get; set; }

    public bool IsArmed { get; set; }

    public DateTime? CooldownEndsAtUtc { get; set; }

    public DateTime? LastTriggeredAtUtc { get; set; }

    public decimal? LastObservedValue { get; set; }

    public int TriggerCount { get; set; }

    public List<AlertNotificationChannel> NotificationChannels { get; set; } = [];
}
