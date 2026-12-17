namespace VirtualEconomyIndex.Worker.Scheduling.Running;

/// <summary>A <c>job_runs</c> row that a recycle left in <c>Running</c> and that the runner set to <c>Failed</c> (architecture section 4.1 step 4).</summary>
public sealed record AbandonedJobRun(long Identifier, string JobName, DateTime StartedAtUtc);
