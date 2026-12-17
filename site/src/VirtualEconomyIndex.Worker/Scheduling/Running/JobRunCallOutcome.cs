namespace VirtualEconomyIndex.Worker.Scheduling.Running;

/// <summary>How a <c>/jobs/run</c> call or a <c>--run-job</c> ended.</summary>
public enum JobRunCallOutcome
{
    /// <summary>The call held the lock and ran its steps (each step succeeded or failed on its own).</summary>
    Completed,

    /// <summary>Another call held the <c>jobs:run</c> lock; nothing ran.</summary>
    LockHeld,

    /// <summary>The named job does not exist; nothing ran.</summary>
    UnknownJob,

    /// <summary><c>job_runs</c> or <c>job_state</c> does not exist; the call ended early.</summary>
    TableMissing,
}
