namespace VirtualEconomyIndex.Domain.Site;

/// <summary>
/// Table <c>job_state</c> (data model section 2.6): the progress of one background job that survives a recycle of the
/// application between <c>/jobs/run</c> calls. The primary key is <see cref="JobName"/>. The job runner writes the table
/// with parameterised SQL; this entity exists for the schema and for reading on <c>/owner/status/</c>.
/// </summary>
public sealed class JobState
{
    public string JobName { get; set; } = string.Empty;
    public string? SavedState { get; set; }
    public bool HasPendingWork { get; set; }
    public DateTime? CurrentRunStartedAtUtc { get; set; }
    public DateTime? LastCompletedRunStartedAtUtc { get; set; }
    public DateTime? LastCompletedAtUtc { get; set; }
    public DateTime? LastStepStartedAtUtc { get; set; }
    public DateTime? LastStepFinishedAtUtc { get; set; }
    public int? RemainingCount { get; set; }
    public int ConsecutiveFailureCount { get; set; }
    public string? LastSummary { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
