namespace VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

/// <summary>
/// The morning window of the daily close, keys of section <c>Jobs:IndexDailyCloseJob</c> beside the schedule. The job runs every
/// <c>IntervalSeconds</c> and closes yesterday only from <see cref="RetryFromUtc"/> to <see cref="RetryUntilUtc"/>, and only while an
/// index still lacks a final close of yesterday, so a provisional or unpublished close is retried during the morning.
/// After <see cref="RetryUntilUtc"/> it only fills in a close that is missing altogether.
/// </summary>
public sealed class IndexDailyCloseWindowOptions
{
    public const string SectionName = "Jobs:IndexDailyCloseJob";

    /// <summary><c>RetryFromUtc</c>: the earliest time of day to close yesterday (default 00:10, after the last hourly rollup).</summary>
    public TimeOnly RetryFromUtc { get; set; } = new(0, 10);

    /// <summary><c>RetryUntilUtc</c>: the latest time of day to try again (default 06:00).</summary>
    public TimeOnly RetryUntilUtc { get; set; } = new(6, 0);
}
