using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;

/// <summary>
/// Fills <c>reference_price_daily</c> with <c>history_basis</c> <c>Backcast</c> for the days before our archive's first daily
/// close of a variant, from the best imported daily series, scaled to that close (task ING-066, decision DATA-10). The first run
/// treats every variant with a series; later runs only those whose series was imported since the previous run started, or whose
/// first own close is new or has become final since then. When a setting of the calculation changes, the next run treats every
/// variant again, so that no days calculated in the old way stay behind, and removes our own prices from before
/// <c>HistoryBackcast:OwnPricesFromUtc</c>. A variant without an own close waits for it, except on a game's own exchange. Rows with basis
/// <c>Archive</c> are not changed otherwise.
/// </summary>
public sealed partial class HistoryBackcastJob(
    IHistoryBackcastStore store,
    IOptions<HistoryBackcastJobOptions> options,
    TimeProvider timeProvider,
    ILogger<HistoryBackcastJob> logger) : IBackgroundJob
{
    /// <summary>Raise this when the code of <see cref="HistoryBackcastSeries"/> gives other prices with the same settings.</summary>
    private const int CalculationVersion = 3;

    private const char PositionSeparator = '|';

    public string Name => nameof(HistoryBackcastJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        var sourceNames = settings.SourcePriority.ToList();
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var calculationKey = CalculationKey(settings);
        var recalculatesAll = !string.Equals(await store.ReadCalculationKeyAsync(cancellationToken), calculationKey, StringComparison.Ordinal);
        var afterVariantIdentifier = ParsePosition(context.SavedState, recalculatesAll ? calculationKey : null);
        // One second earlier, because job_state and the import times hold whole seconds.
        var importedSinceUtc = recalculatesAll ? null : context.PreviousSuccessStartedAtUtc?.AddSeconds(-1);
        IReadOnlyDictionary<string, IReadOnlyList<(DateOnly Date, decimal UnitsPerUnitedStatesDollar)>>? exchangeRates = null;
        var variantCount = 0;
        var dayCount = 0;
        var unconvertedCount = 0;
        var isComplete = false;
        var fromDate = today.AddDays(-settings.MaximumDays);
        do
        {
            var variants = await store.ReadChangedVariantsAsync(
                sourceNames, afterVariantIdentifier, importedSinceUtc, today, settings.VariantsPerBatch, cancellationToken);
            if (variants.Count > 0)
            {
                exchangeRates ??= await store.ReadExchangeRatesAsync(cancellationToken);
                if (recalculatesAll && settings.OwnPricesFromUtc is { } ownPricesFrom)
                {
                    await store.DeleteOwnPricesBeforeAsync(variants, ownPricesFrom.UtcDateTime, cancellationToken);
                }

                var firstOwnCloses = await store.ReadFirstOwnClosesAsync(variants, cancellationToken);
                var points = (await store.ReadSourcePointsAsync(sourceNames, variants, fromDate, cancellationToken))
                    .ToLookup(point => point.VariantIdentifier);
                var days = new List<BackcastDay>();
                var firstDays = new Dictionary<int, DateOnly>();
                foreach (var variant in variants)
                {
                    var series = HistoryBackcastSeries.Create(variant, points[variant], firstOwnCloses.GetValueOrDefault(variant), today, exchangeRates, settings, out var unconverted);
                    unconvertedCount += unconverted;
                    if (series.Count > 0)
                    {
                        days.AddRange(series);
                        firstDays[variant] = series[0].PriceDate;
                    }
                    else if (recalculatesAll && unconverted == 0)
                    {
                        // No source fits any more: what an earlier calculation wrote does not stay behind.
                        firstDays[variant] = today;
                    }
                }

                await store.DeleteEarlierBackcastAsync(firstDays, fromDate, cancellationToken);
                await store.UpsertAsync(days, settings.WriteBatchSize, cancellationToken);
                variantCount += variants.Count;
                dayCount += days.Count;
                afterVariantIdentifier = variants[^1];
            }

            isComplete = variants.Count < settings.VariantsPerBatch;
        }
        while (!isComplete && timeProvider.GetUtcNow().UtcDateTime < context.DeadlineUtc);

        if (isComplete && recalculatesAll)
        {
            // The variants without an imported series, which the batches do not read.
            if (settings.OwnPricesFromUtc is { } ownPricesFrom)
            {
                await store.DeleteOwnPricesBeforeAsync(null, ownPricesFrom.UtcDateTime, cancellationToken);
            }

            await store.WriteCalculationKeyAsync(calculationKey, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        }

        LogStep(Name, variantCount, dayCount);
        if (unconvertedCount > 0)
        {
            LogUnconverted(Name, unconvertedCount, settings.MaximumRateAgeDays);
        }

        var summary = string.Create(
            CultureInfo.InvariantCulture,
            $"{variantCount} variants, {dayCount} backcast days written, {unconvertedCount} prices without an exchange rate.");
        return isComplete
            ? JobStepResult.Completed(variantCount, 0, summary)
            : JobStepResult.Continue(FormatPosition(afterVariantIdentifier, recalculatesAll ? calculationKey : null), variantCount, 0, null, summary);
    }

    /// <summary>Everything that decides which prices a series gives.</summary>
    private static string CalculationKey(HistoryBackcastJobOptions settings) => string.Create(
        CultureInfo.InvariantCulture,
        $"{CalculationVersion};{string.Join(',', settings.SourcePriority)};{settings.MedianSaleWindowDays};{settings.AverageSaleWindowDays};{settings.MinimumShareOfDaysPercent};{settings.MaximumRateAgeDays};{settings.MaximumAnchorDistanceDays};{settings.MaximumScaleFactor};{settings.OwnPricesFromUtc?.UtcDateTime:s}")
        + string.Concat(settings.SourceRules.OrderBy(rule => rule.Key, StringComparer.Ordinal).Select(rule => string.Create(
            CultureInfo.InvariantCulture, $";{rule.Key}:{rule.Value.WindowDays}:{rule.Value.MaximumAnchorDistanceDays}")));

    private static string FormatPosition(int variantIdentifier, string? calculationKey) =>
        variantIdentifier.ToString(CultureInfo.InvariantCulture) + (calculationKey is null ? string.Empty : PositionSeparator + calculationKey);

    /// <summary>
    /// The last variant of the previous step; 0 at the start of a run, and when a recalculation of every variant begins in the middle of
    /// another run. Unreadable state is an error, not a silent restart.
    /// </summary>
    private static int ParsePosition(string? savedState, string? calculationKey)
    {
        if (string.IsNullOrWhiteSpace(savedState))
        {
            return 0;
        }

        var parts = savedState.Split(PositionSeparator, 2);
        if (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var position))
        {
            throw new InvalidOperationException("The saved state of HistoryBackcastJob is not a variant identifier.");
        }

        return calculationKey is null || (parts.Length == 2 && string.Equals(parts[1], calculationKey, StringComparison.Ordinal)) ? position : 0;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{JobName}: {VariantCount} variants, {DayCount} backcast days written.")]
    private partial void LogStep(string jobName, int variantCount, int dayCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{JobName}: {UnconvertedCount} prices left out, no exchange rate of their day or the {MaximumRateAgeDays} days before.")]
    private partial void LogUnconverted(string jobName, int unconvertedCount, int maximumRateAgeDays);
}
