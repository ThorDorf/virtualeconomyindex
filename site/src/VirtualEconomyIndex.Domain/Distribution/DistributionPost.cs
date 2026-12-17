namespace VirtualEconomyIndex.Domain.Distribution;

public sealed class DistributionPost
{
    public long Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public string PostType { get; set; } = string.Empty;
    public string ChannelName { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string? ImageFileName { get; set; }
    public string? AlternativeText { get; set; }
    public string? TargetUrl { get; set; }
    public string? RelatedEntityType { get; set; }
    public int? RelatedEntityIdentifier { get; set; }
    public DateTime ScheduledAtUtc { get; set; }
    public DistributionPostState State { get; set; }
    public DistributionApprovalState ApprovalState { get; set; }
    public string? HoldReason { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public string? ExternalPostIdentifier { get; set; }
    public byte AttemptCount { get; set; }
    public DateTime? SentAtUtc { get; set; }
    public string? LastError { get; set; }
    public string DeduplicationKey { get; set; } = string.Empty;
    public string LanguageCode { get; set; } = "en";
    public DateTime? HoldNotifiedAtUtc { get; set; }
}
