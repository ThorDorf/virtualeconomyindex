namespace VirtualEconomyIndex.Worker.Scheduling.Running;

/// <summary>The values of <c>job_runs.status</c> (data model section 2.6).</summary>
public static class JobRunStatusNames
{
    /// <summary>The step has started and not ended; a recycle can leave a row in this state (architecture section 4.1 step 4).</summary>
    public const string Running = "Running";

    public const string Succeeded = "Succeeded";

    public const string Failed = "Failed";

    /// <summary>The step did not start because another call held the <c>jobs:run</c> lock.</summary>
    public const string Skipped = "Skipped";
}
