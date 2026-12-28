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
    HistoryBackcastCalculator calculator,
    IOptions<HistoryBackcastJobOptions> options,
    TimeProvider timeProvider,
    ILogger<HistoryBackcastJob> logger) : IBackgroundJob
{
    private const char PositionSeparator = '|';

    public string Name => nameof(HistoryBackcastJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        var sourceNames = settings.SourcePriority.ToList();
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var calculationKey = calculator.CalculationKey;
        var recalculatesAll = await calculator.IsRecalculationPendingAsync(cancellationToken);
        var afterVariantIdentifier = ParsePosition(context.SavedState, recalculatesAll ? calculationKey : null);
        // One second earlier, because job_state and the import times hold whole seconds.
        var importedSinceUtc = recalculatesAll ? null : context.PreviousSuccessStartedAtUtc?.AddSeconds(-1);
        var variantCount = 0;
        var dayCount = 0;
        var unconvertedCount = 0;
        var isComplete = false;
        var lastVariantIdentifier = await store.ReadLastVariantAsync(cancellationToken);
        do
        {
            var searchedUntil = (int)Math.Min((long)afterVariantIdentifier + settings.VariantsPerSearch, lastVariantIdentifier);
            var variants = await store.ReadChangedVariantsAsync(
                sourceNames, afterVariantIdentifier, searchedUntil, importedSinceUtc, today, settings.MaximumLevelFactor, settings.VariantsPerBatch, cancellationToken);
            if (variants.Count > 0)
            {
                var result = await calculator.CalculateAsync(variants, recalculatesAll, cancellationToken);
                variantCount += variants.Count;
                dayCount += result.DayCount;
                unconvertedCount += result.UnconvertedCount;
            }

            // A full batch may have left some of the range for the next one.
            afterVariantIdentifier = variants.Count < settings.VariantsPerBatch ? Math.Max(afterVariantIdentifier, searchedUntil) : variants[^1];
            isComplete = afterVariantIdentifier >= lastVariantIdentifier;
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
