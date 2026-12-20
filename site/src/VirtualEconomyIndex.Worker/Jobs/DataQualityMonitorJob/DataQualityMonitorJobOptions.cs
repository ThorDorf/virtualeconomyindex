using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob;

/// <summary>
/// The section <c>DataQuality</c> (task ING-048): the thresholds of the checks of <see cref="DataQualityMonitorJob"/>. They
/// follow the warning and error rules of architecture section 9.7 and the two outlier rules of decision PROD-4.
/// </summary>
public sealed class DataQualityMonitorJobOptions : IValidatableObject
{
    public const string SectionName = "DataQuality";

    /// <summary><c>DataQuality:ConnectorWarningIntervals</c>: warn when an enabled connector has had no success for this many polling intervals (default 3).</summary>
    [Range(1, 100000)]
    public int ConnectorWarningIntervals { get; set; } = 3;

    /// <summary><c>DataQuality:ConnectorCriticalIntervals</c>: critical at this many polling intervals without success (default 12).</summary>
    [Range(1, 100000)]
    public int ConnectorCriticalIntervals { get; set; } = 12;

    /// <summary><c>DataQuality:FreshSummariesWarningPercent</c>: warn when the share of fresh summaries is below this percentage (default 80).</summary>
    [Range(typeof(decimal), "0", "100")]
    public decimal FreshSummariesWarningPercent { get; set; } = 80m;

    /// <summary><c>DataQuality:FreshSummariesCriticalPercent</c>: critical when the share of fresh summaries is below this percentage (default 50).</summary>
    [Range(typeof(decimal), "0", "100")]
    public decimal FreshSummariesCriticalPercent { get; set; } = 50m;

    /// <summary><c>DataQuality:MaximumRejectedPercent</c>: warn when the last poll's rejected share of fetched observations is above this (default 5).</summary>
    [Range(typeof(decimal), "0", "100")]
    public decimal MaximumRejectedPercent { get; set; } = 5m;

    /// <summary><c>DataQuality:MaximumExcludedAskPercent</c>: warn when the share of variants with an excluded ask is above this (default 10).</summary>
    [Range(typeof(decimal), "0", "100")]
    public decimal MaximumExcludedAskPercent { get; set; } = 10m;

    /// <summary><c>DataQuality:MaximumUnmatchedPercent</c>: warn when the last poll's unmatched share of fetched observations is above this (default 20).</summary>
    [Range(typeof(decimal), "0", "100")]
    public decimal MaximumUnmatchedPercent { get; set; } = 20m;

    /// <summary><c>DataQuality:JobFailureWarningCount</c>: warn when a job's newest rows, this many, are all <c>Failed</c> (default 2).</summary>
    [Range(1, 1000)]
    public int JobFailureWarningCount { get; set; } = 2;

    /// <summary><c>DataQuality:JobFailureCriticalCount</c>: critical when a job's newest rows, this many, are all <c>Failed</c> (default 3).</summary>
    [Range(1, 1000)]
    public int JobFailureCriticalCount { get; set; } = 3;

    /// <summary>
    /// <c>DataQuality:MinimumCurrentAsks</c>: a variant is part of the reference outlier check when it has at least this many
    /// current asks (default 3, the "3 or more" of task ING-048).
    /// </summary>
    [Range(1, 255)]
    public int MinimumCurrentAsks { get; set; } = 3;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ConnectorCriticalIntervals < ConnectorWarningIntervals)
        {
            yield return new ValidationResult(
                "DataQuality:ConnectorCriticalIntervals must not be below DataQuality:ConnectorWarningIntervals.",
                [nameof(ConnectorCriticalIntervals)]);
        }

        if (FreshSummariesCriticalPercent > FreshSummariesWarningPercent)
        {
            yield return new ValidationResult(
                "DataQuality:FreshSummariesCriticalPercent must not be above DataQuality:FreshSummariesWarningPercent.",
                [nameof(FreshSummariesCriticalPercent)]);
        }

        if (JobFailureCriticalCount < JobFailureWarningCount)
        {
            yield return new ValidationResult(
                "DataQuality:JobFailureCriticalCount must not be below DataQuality:JobFailureWarningCount.",
                [nameof(JobFailureCriticalCount)]);
        }
    }
}
