namespace VirtualEconomyIndex.Worker.Scheduling;

/// <summary>
/// The schedule of one job, read from <c>Jobs:&lt;Name&gt;</c> by <see cref="JobScheduleReader.Read"/>
/// (architecture sections 4.1 and 8). Exactly one of <see cref="IntervalSeconds"/> and <see cref="DailyAtUtc"/> is set.
/// <see cref="DaysOfWeek"/> (weekly jobs) and <see cref="DayOfMonth"/> (monthly jobs) are only used with
/// <see cref="DailyAtUtc"/> and never together.
/// </summary>
/// <param name="Name">The job name; the configuration section is <c>Jobs:&lt;Name&gt;</c>.</param>
/// <param name="Enabled">The job switch, <c>Jobs:&lt;Name&gt;:Enabled</c>.</param>
/// <param name="IntervalSeconds">An interval job is due this many seconds after the start of its last completed run.</param>
/// <param name="DailyAtUtc">A daily job is due at the first call after this time of day.</param>
/// <param name="TimeoutSeconds">The longest one step may take; the runner always cuts it to the call budget.</param>
/// <param name="RunAtStartup">A job that has never completed is due at once instead of at its first scheduled time.</param>
/// <param name="DaysOfWeek">The days a daily job runs on; empty means every day.</param>
/// <param name="DayOfMonth">The day of the month (1 to 28) a daily job runs on; null means every day.</param>
public sealed record JobScheduleOptions(
    string Name,
    bool Enabled,
    int? IntervalSeconds,
    TimeOnly? DailyAtUtc,
    int TimeoutSeconds,
    bool RunAtStartup,
    IReadOnlyList<DayOfWeek> DaysOfWeek,
    int? DayOfMonth)
{
    /// <summary>The value of <c>Jobs:&lt;Name&gt;:TimeoutSeconds</c> when the key is absent (architecture section 8).</summary>
    public const int DefaultTimeoutSeconds = 600;
}
