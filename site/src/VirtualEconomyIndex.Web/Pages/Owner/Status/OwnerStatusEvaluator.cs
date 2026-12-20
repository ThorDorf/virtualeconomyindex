namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

/// <summary>
/// The warning and error rules of architecture section 9.7, with every threshold from <see cref="OwnerStatusOptions"/> and
/// the call interval from <c>Jobs:CallIntervalSeconds</c>. Pure: it reads nothing and takes the time as an argument.
/// </summary>
public sealed class OwnerStatusEvaluator(OwnerStatusOptions options, int callIntervalSeconds)
{
    private const double BytesPerMegabyte = 1024.0 * 1024.0;

    private TimeSpan CallInterval => TimeSpan.FromSeconds(callIntervalSeconds);

    /// <summary>No call for <c>JobRunCallWarningIntervals</c> intervals is a warning, for <c>JobRunCallErrorIntervals</c> an error. A call that was never recorded is an error.</summary>
    public StatusLevel JobRunCall(JobRunCallStatus call, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(call);

        var lastCallAtUtc = call.FinishedAtUtc ?? call.StartedAtUtc;
        if (lastCallAtUtc is null)
        {
            return StatusLevel.Error;
        }

        return ByAge(nowUtc - lastCallAtUtc.Value, options.JobRunCallWarningIntervals * CallInterval, options.JobRunCallErrorIntervals * CallInterval);
    }

    /// <summary>
    /// Consecutive failures at or above <c>JobWarningConsecutiveFailures</c> or <c>JobErrorConsecutiveFailures</c>; or pending work
    /// for more than <c>JobPendingWarningMinutes</c> (a warning).
    /// </summary>
    public StatusLevel Job(JobStatusRow job, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(job);

        if (job.ConsecutiveFailureCount >= options.JobErrorConsecutiveFailures)
        {
            return StatusLevel.Error;
        }

        if (job.ConsecutiveFailureCount >= options.JobWarningConsecutiveFailures)
        {
            return StatusLevel.Warning;
        }

        if (job.HasPendingWork
            && job.CurrentRunStartedAtUtc is { } currentRunStartedAtUtc
            && nowUtc - currentRunStartedAtUtc > TimeSpan.FromMinutes(options.JobPendingWarningMinutes))
        {
            return StatusLevel.Warning;
        }

        return StatusLevel.Ok;
    }

    /// <summary>
    /// No success for <c>ConnectorWarningIntervals</c> or <c>ConnectorErrorIntervals</c> call intervals. A connector that has
    /// never succeeded is judged by its consecutive failures with the job thresholds; one never attempted is fine.
    /// </summary>
    public StatusLevel Connector(ConnectorStatusRow connector, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(connector);

        if (connector.LastSuccessAtUtc is null)
        {
            if (connector.LastAttemptAtUtc is null)
            {
                return StatusLevel.Ok;
            }

            return connector.ConsecutiveFailureCount >= options.JobErrorConsecutiveFailures ? StatusLevel.Error : StatusLevel.Warning;
        }

        return ByAge(nowUtc - connector.LastSuccessAtUtc.Value, options.ConnectorWarningIntervals * CallInterval, options.ConnectorErrorIntervals * CallInterval);
    }

    /// <summary>A fresh share under <c>FreshShareWarningPercent</c> is a warning, under <c>FreshShareErrorPercent</c> an error.</summary>
    public StatusLevel FreshShare(FreshShareRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (row.FreshPercent is not { } percent)
        {
            return StatusLevel.Ok;
        }

        if (percent < options.FreshShareErrorPercent)
        {
            return StatusLevel.Error;
        }

        return percent < options.FreshShareWarningPercent ? StatusLevel.Warning : StatusLevel.Ok;
    }

    /// <summary>The database size as a percentage of <c>DatabaseSizeLimitBytes</c>.</summary>
    public double DatabaseSizePercent(long totalBytes) => 100.0 * totalBytes / options.DatabaseSizeLimitBytes;

    /// <summary>The total database size against <c>DatabaseSizeWarningPercent</c> and <c>DatabaseSizeErrorPercent</c> of the plan's limit.</summary>
    public StatusLevel DatabaseSize(long totalBytes)
    {
        var percent = DatabaseSizePercent(totalBytes);
        if (percent >= options.DatabaseSizeErrorPercent)
        {
            return StatusLevel.Error;
        }

        return percent >= options.DatabaseSizeWarningPercent ? StatusLevel.Warning : StatusLevel.Ok;
    }

    /// <summary>A working set over <c>WorkingSetWarningMegabytes</c> is a warning, over <c>WorkingSetErrorMegabytes</c> an error.</summary>
    public StatusLevel WorkingSet(long workingSetBytes)
    {
        var megabytes = workingSetBytes / BytesPerMegabyte;
        if (megabytes > options.WorkingSetErrorMegabytes)
        {
            return StatusLevel.Error;
        }

        return megabytes > options.WorkingSetWarningMegabytes ? StatusLevel.Warning : StatusLevel.Ok;
    }

    private static StatusLevel ByAge(TimeSpan age, TimeSpan warningAge, TimeSpan errorAge)
    {
        if (age >= errorAge)
        {
            return StatusLevel.Error;
        }

        return age >= warningAge ? StatusLevel.Warning : StatusLevel.Ok;
    }
}
