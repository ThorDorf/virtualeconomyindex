using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Writers;

namespace VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;

/// <summary>
/// Recomputes the daily rows of a range of days (architecture section 4.2, <c>DailyRollupJob</c>): per day and range of variants it calls
/// <see cref="IDailyRollupWriter"/> for <c>price_rollups_daily</c>, then upserts <c>reference_price_daily</c> through
/// <see cref="IReferencePriceDailyWriter"/> (the daily rollup writer does not write that table). Days run oldest first, because a day's open is the close of the day
/// before. Used by the job, by the index closes (ING-036) and by the replay command (ING-047).
/// </summary>
public sealed partial class DailyRollupRecomputer(
    IDailyRollupWriter dailyRollupWriter,
    IReferencePriceDailyWriter referencePriceDailyWriter,
    IOptions<DailyRollupOptions> options,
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
        var result = await RecomputeUntilAsync(fromDate, toDate, 1, null, cancellationToken).ConfigureAwait(false);
        return result.RowCount;
    }

    /// <summary>
    /// Like <see cref="RecomputeAsync"/>, but stops before the next range of variants once <paramref name="deadlineUtc"/> has passed.
    /// At least one range is recomputed per call, so repeated calls always make progress. The first day starts at
    /// <paramref name="firstVariant"/>, the others at the first variant.
    /// </summary>
    public async Task<DailyRollupRecomputeResult> RecomputeUntilAsync(
        DateOnly fromDate,
        DateOnly toDate,
        int firstVariant,
        DateTime? deadlineUtc,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var dayCount = 0;
        var rollupRowCount = 0;
        var referenceRowCount = 0;
        var date = fromDate;
        var variant = firstVariant;
        var variantsPerStatement = options.Value.VariantsPerStatement;
        var lastVariant = await referencePriceDailyWriter.ReadLastVariantAsync(cancellationToken).ConfigureAwait(false);
        var isFirstRange = true;
        while (date <= toDate)
        {
            if (!isFirstRange && deadlineUtc is { } deadline && timeProvider.GetUtcNow().UtcDateTime >= deadline)
            {
                break;
            }

            var rangeEnd = variant + variantsPerStatement - 1;
            rollupRowCount += await dailyRollupWriter.RollUpAsync(date, date, variant, rangeEnd, cancellationToken).ConfigureAwait(false);
            referenceRowCount += await referencePriceDailyWriter.UpsertAsync(date, date == today, variant, rangeEnd, cancellationToken).ConfigureAwait(false);
            isFirstRange = false;
            variant += variantsPerStatement;
            if (variant > lastVariant)
            {
                dayCount++;
                date = date.AddDays(1);
                variant = 1;
            }
        }

        LogRecomputed(logger, fromDate, toDate, dayCount, rollupRowCount, referenceRowCount);
        return new DailyRollupRecomputeResult(dayCount, rollupRowCount + referenceRowCount, date, variant, date > toDate);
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
