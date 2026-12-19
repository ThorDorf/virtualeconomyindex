using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Data.Writers;

namespace VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;

/// <summary>
/// Recomputes the daily rows of a range of days (architecture section 4.2, <c>DailyRollupJob</c>): per day it calls
/// <see cref="IDailyRollupWriter"/> for <c>price_rollups_daily</c>, then upserts <c>reference_price_daily</c> through
/// <see cref="IReferencePriceDailyWriter"/> (the daily rollup writer does not write that table). Days run oldest first, because a day's open is the close of the day
/// before. Used by the job, by the index closes (ING-036) and by the replay command (ING-047).
/// </summary>
public sealed partial class DailyRollupRecomputer(
    IDailyRollupWriter dailyRollupWriter,
    IReferencePriceDailyWriter referencePriceDailyWriter,
    TimeProvider timeProvider,
    ILogger<DailyRollupRecomputer> logger)
{
    /// <summary>
    /// Recomputes every day from <paramref name="fromDate"/> to <paramref name="toDate"/>, both included, oldest first. A
    /// range whose end is before its start has no days.
    /// </summary>
    /// <returns>The sum of the row counts MySQL reported for both tables.</returns>
    public async Task<int> RecomputeAsync(DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var dayCount = 0;
        var rollupRowCount = 0;
        var referenceRowCount = 0;
        for (var date = fromDate; date <= toDate; date = date.AddDays(1))
        {
            rollupRowCount += await dailyRollupWriter.RollUpAsync(date, date, cancellationToken).ConfigureAwait(false);
            referenceRowCount += await referencePriceDailyWriter.UpsertAsync(date, date == today, cancellationToken).ConfigureAwait(false);
            dayCount++;
        }

        LogRecomputed(logger, fromDate, toDate, dayCount, rollupRowCount, referenceRowCount);
        return rollupRowCount + referenceRowCount;
    }

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "Daily rollup recomputed {DayCount} days of {FromDate:yyyy-MM-dd} to {ToDate:yyyy-MM-dd}: {RollupRowCount} rollup rows, {ReferenceRowCount} reference price rows affected.")]
    private static partial void LogRecomputed(
        ILogger logger,
        DateOnly fromDate,
        DateOnly toDate,
        int dayCount,
        int rollupRowCount,
        int referenceRowCount);
}
