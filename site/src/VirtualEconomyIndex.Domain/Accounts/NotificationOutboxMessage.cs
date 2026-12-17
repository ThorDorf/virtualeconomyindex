namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>notification_outbox</c> table (data model section 2.5 or 2.6).</summary>
public sealed class NotificationOutboxMessage
{
    public long Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public long? UserIdentifier { get; set; }

    public NotificationChannelType ChannelType { get; set; }

    public string RecipientAddress { get; set; } = string.Empty;

    public string TemplateName { get; set; } = string.Empty;

    public string PayloadJson { get; set; } = string.Empty;

    public string DeduplicationKey { get; set; } = string.Empty;

    public NotificationOutboxStatus Status { get; set; }

    public byte AttemptCount { get; set; }

    public DateTime NextAttemptAtUtc { get; set; }

    public DateTime? SentAtUtc { get; set; }

    public string? LastError { get; set; }
}
