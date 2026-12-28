using System.Globalization;
using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;

/// <summary>
/// Turns hourly rows into daily rows and writes <c>reference_price_daily</c> (architecture section 4.2; data model
/// sections 2.2 and 3). Every run recomputes yesterday and today (UTC), so a late hourly row is picked up. It goes
/// through the variants in ranges and stops between two of them when the time of the step is used; the next step goes on there. Every write is an upsert, so a repeated step or run leaves the same rows; a failure is thrown, so the runner
/// records <c>Failed</c> and the next scheduled run retries.
/// </summary>
public sealed partial class DailyRollupJob(
    DailyRollupRecomputer recomputer,
    TimeProvider timeProvider,
    ILogger<DailyRollupJob> logger) : IBackgroundJob
{
    private const string DayFormat = "yyyy-MM-dd";
    private const char StateSeparator = '/';

    public string Name => nameof(DailyRollupJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var (firstDay, firstVariant) = context.SavedState is null ? (today.AddDays(-1), 1) : ReadState(context.SavedState);
        var result = await recomputer
            .RecomputeUntilAsync(firstDay, today, firstVariant, context.DeadlineUtc, cancellationToken)
            .ConfigureAwait(false);
        if (!result.IsComplete)
        {
            var nextDay = result.NextDate.ToString(DayFormat, CultureInfo.InvariantCulture);
            return JobStepResult.Continue(
                string.Create(CultureInfo.InvariantCulture, $"{nextDay}{StateSeparator}{result.NextVariant}"),
                result.DayCount,
                0,
                today.DayNumber - result.NextDate.DayNumber + 1,
                string.Create(CultureInfo.InvariantCulture, $"Recomputed {result.DayCount} days ({result.RowCount} rows affected); {nextDay} follows from variant {result.NextVariant}."));
        }

        LogCompleted(logger, firstDay, today, result.DayCount, result.RowCount);
        return JobStepResult.Completed(
            result.DayCount,
            0,
            string.Create(CultureInfo.InvariantCulture, $"Recomputed {result.DayCount} days ({result.RowCount} rows affected) of {firstDay:yyyy-MM-dd} to {today:yyyy-MM-dd}."));
    }

    /// <summary>The next day and, after the separator, its next variant; a state without a variant starts at the first one.</summary>
    private static (DateOnly Day, int FirstVariant) ReadState(string savedState)
    {
        var parts = savedState.Split(StateSeparator);
        return (
            DateOnly.ParseExact(parts[0], DayFormat, CultureInfo.InvariantCulture),
            parts.Length > 1 ? int.Parse(parts[1], CultureInfo.InvariantCulture) : 1);
    }

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "Daily rollup run of {FromDate:yyyy-MM-dd} to {ToDate:yyyy-MM-dd}: {DayCount} days, {RowCount} rows affected.")]
    private static partial void LogCompleted(ILogger logger, DateOnly fromDate, DateOnly toDate, int dayCount, int rowCount);
}
