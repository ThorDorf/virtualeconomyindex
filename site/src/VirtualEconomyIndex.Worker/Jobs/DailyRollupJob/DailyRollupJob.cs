using System.Globalization;
using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;

/// <summary>
/// Turns hourly rows into daily rows and writes <c>reference_price_daily</c> (architecture section 4.2; data model
/// sections 2.2 and 3). Every run recomputes yesterday and today (UTC), so a late hourly row is picked up. Both days fit in
/// one step. Every write is an upsert, so a repeated step or run leaves the same rows; a failure is thrown, so the runner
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
        var rowCount = await recomputer.RecomputeAsync(yesterday, today, cancellationToken).ConfigureAwait(false);
        LogCompleted(logger, yesterday, today, 2, rowCount);
        return JobStepResult.Completed(
            2,
            0,
            string.Create(CultureInfo.InvariantCulture, $"Recomputed 2 days ({rowCount} rows affected) of {yesterday:yyyy-MM-dd} to {today:yyyy-MM-dd}."));
    }

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "Daily rollup run of {FromDate:yyyy-MM-dd} to {ToDate:yyyy-MM-dd}: {DayCount} days, {RowCount} rows affected.")]
    private static partial void LogCompleted(ILogger logger, DateOnly fromDate, DateOnly toDate, int dayCount, int rowCount);
}
