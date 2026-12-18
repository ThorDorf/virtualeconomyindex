namespace VirtualEconomyIndex.Domain.Distribution;

public sealed class NewsletterIssue
{
    public long Identifier { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateOnly IssueDate { get; set; }
    public string Edition { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string BodyHtml { get; set; } = string.Empty;
    public string BodyText { get; set; } = string.Empty;
    public NewsletterIssueState State { get; set; }
    public long? LastSentSubscriptionIdentifier { get; set; }
    public DateTime? SentAtUtc { get; set; }
    public int? DeliveredCount { get; set; }
    public int? UniqueClickCount { get; set; }
}
