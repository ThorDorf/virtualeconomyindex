namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>One row of the <c>billing_webhook_events</c> table (data model section 2.5 or 2.6).</summary>
public sealed class BillingWebhookEvent
{
    public long Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public string ProviderName { get; set; } = string.Empty;

    public string ProviderEventIdentifier { get; set; } = string.Empty;

    public string EventType { get; set; } = string.Empty;

    public string PayloadJson { get; set; } = string.Empty;

    public DateTime? ProcessedAtUtc { get; set; }

    public string? ProcessingError { get; set; }
}
