using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob;

/// <summary>
/// The <c>Retention</c> configuration section (architecture section 8), with its values in
/// <c>Configuration/Worker.DataRetentionJob.json</c>. Every period is a number of days.
/// </summary>
public sealed class DataRetentionJobOptions
{
    public const string SectionName = "Retention";

    [Range(1, int.MaxValue)]
    public int RawObservationDays { get; set; } = 14;

    [Range(1, int.MaxValue)]
    public int HourlyRollupDays { get; set; } = 90;

    [Range(1, int.MaxValue)]
    public int JobRunDays { get; set; } = 30;

    [Range(1, int.MaxValue)]
    public int AlertEventDays { get; set; } = 365;

    [Range(1, int.MaxValue)]
    public int AffiliateClickDays { get; set; } = 730;

    [Range(1, int.MaxValue)]
    public int NotificationOutboxDays { get; set; } = 30;

    [Range(1, int.MaxValue)]
    public int WebhookEventDays { get; set; } = 90;

    [Range(1, int.MaxValue)]
    public int AccountDeletionLogDays { get; set; } = 400;

    [Range(1, int.MaxValue)]
    public int NewsletterConsentProofDays { get; set; } = 730;

    [Range(1, int.MaxValue)]
    public int ThrottleCounterDays { get; set; } = 30;

    [Range(1, int.MaxValue)]
    public int ExportUsageCounterDays { get; set; } = 730;

    [Range(1, int.MaxValue)]
    public int ApplicationLogDays { get; set; } = 14;

    [Range(1, int.MaxValue)]
    public int CacheInvalidationEventDays { get; set; } = 1;

    [Range(1, int.MaxValue)]
    public int DeleteBatchSize { get; set; } = 10000;
}
