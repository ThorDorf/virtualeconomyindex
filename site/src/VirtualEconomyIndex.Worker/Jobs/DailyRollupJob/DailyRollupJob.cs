using System.Globalization;
using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;

/// <summary>
/// Turns hourly rows into daily rows and writes <c>reference_price_daily</c> (architecture section 4.2; data model
/// sections 2.2 and 3). Every run recomputes yesterday and today (UTC), so a late hourly row is picked up. Today
/// waits for a second step when yesterday took more than half of the time. Every write is an upsert, so a repeated step or run leaves the same rows; a failure is thrown, so the runner
/// records <c>Failed</c> and the next scheduled run retries.
/// </summary>
public sealed partial class DailyRollupJob(
    DailyRollupRecomputer recomputer,
    TimeProvider timeProvider,
    ILogger<DailyRollupJob> logger) : IBackgroundJob
{
    public string Name => nameof(DailyRollupJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var yesterday = today.AddDays(-1);
        var todayText = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var firstDay = context.SavedState == todayText ? today : yesterday;
        var rowCount = 0;
        if (firstDay == yesterday)
        {
            var startedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
            rowCount = await recomputer.RecomputeAsync(yesterday, yesterday, cancellationToken).ConfigureAwait(false);
            var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
            if (nowUtc + (nowUtc - startedAtUtc) > context.DeadlineUtc)
            {
                return JobStepResult.Continue(todayText, 1, 0, 1, string.Create(CultureInfo.InvariantCulture, $"Recomputed {yesterday:yyyy-MM-dd} ({rowCount} rows affected); {todayText} follows."));
            }
        }

        rowCount += await recomputer.RecomputeAsync(today, today, cancellationToken).ConfigureAwait(false);
        var dayCount = today.DayNumber - firstDay.DayNumber + 1;
        LogCompleted(logger, firstDay, today, dayCount, rowCount);
        return JobStepResult.Completed(
            dayCount,
            0,
            string.Create(CultureInfo.InvariantCulture, $"Recomputed {dayCount} days ({rowCount} rows affected) of {firstDay:yyyy-MM-dd} to {todayText}."));
    }

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "Daily rollup run of {FromDate:yyyy-MM-dd} to {ToDate:yyyy-MM-dd}: {DayCount} days, {RowCount} rows affected.")]
    private static partial void LogCompleted(ILogger logger, DateOnly fromDate, DateOnly toDate, int dayCount, int rowCount);
}
