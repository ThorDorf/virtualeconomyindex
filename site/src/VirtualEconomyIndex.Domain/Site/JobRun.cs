namespace VirtualEconomyIndex.Domain.Site;

public sealed class JobRun
{
    public long Identifier { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public string JobName { get; set; } = string.Empty;
    public DateTime StartedAtUtc { get; set; }
    public DateTime? FinishedAtUtc { get; set; }
    public JobRunStatus Status { get; set; }
    public int ProcessedCount { get; set; }
    public int FailedCount { get; set; }
    public string? Summary { get; set; }
    public string? ErrorText { get; set; }
    public string HostName { get; set; } = string.Empty;
}
