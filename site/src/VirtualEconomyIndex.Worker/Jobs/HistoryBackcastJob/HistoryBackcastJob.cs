using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;

/// <summary>
/// Fills <c>reference_price_daily</c> with <c>history_basis</c> <c>Backcast</c> for the days before our archive's first daily
/// close of a variant, from the best imported daily series, scaled to that close (task ING-066, decision DATA-10). The first run
/// treats every variant with a series; later runs only those whose series was imported since the previous run started, or whose
/// first own close is new or has become final since then. A variant without an own close waits for it. Rows with basis
/// <c>Archive</c> are never changed.
/// </summary>
public sealed partial class HistoryBackcastJob(
    IHistoryBackcastStore store,
    IOptions<HistoryBackcastJobOptions> options,
    TimeProvider timeProvider,
    ILogger<HistoryBackcastJob> logger) : IBackgroundJob
{
    public string Name => nameof(HistoryBackcastJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        var sourceNames = settings.SourcePriority.ToList();
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var afterVariantIdentifier = ParsePosition(context.SavedState);
        // One second earlier, because job_state and the import times hold whole seconds.
        var importedSinceUtc = context.PreviousSuccessStartedAtUtc?.AddSeconds(-1);
        IReadOnlyDictionary<string, IReadOnlyList<(DateOnly Date, decimal UnitsPerUnitedStatesDollar)>>? exchangeRates = null;
        var variantCount = 0;
        var dayCount = 0;
        var unconvertedCount = 0;
        var isComplete = false;
        do
        {
            var variants = await store.ReadChangedVariantsAsync(
                sourceNames, afterVariantIdentifier, importedSinceUtc, today, settings.VariantsPerBatch, cancellationToken);
            if (variants.Count > 0)
            {
                exchangeRates ??= await store.ReadExchangeRatesAsync(cancellationToken);
                var firstOwnCloses = await store.ReadFirstOwnClosesAsync(variants, cancellationToken);
                var points = (await store.ReadSourcePointsAsync(sourceNames, variants, today.AddDays(-settings.MaximumDays), cancellationToken))
                    .ToLookup(point => point.VariantIdentifier);
                var days = new List<BackcastDay>();
                foreach (var variant in variants)
                {
                    if (!firstOwnCloses.TryGetValue(variant, out var firstOwnClose))
                    {
                        continue;
                    }

                    days.AddRange(HistoryBackcastSeries.Create(variant, points[variant], firstOwnClose, exchangeRates, settings, out var unconverted));
                    unconvertedCount += unconverted;
                }

                await store.UpsertAsync(days, settings.WriteBatchSize, cancellationToken);
                variantCount += variants.Count;
                dayCount += days.Count;
                afterVariantIdentifier = variants[^1];
            }

            isComplete = variants.Count < settings.VariantsPerBatch;
        }
        while (!isComplete && timeProvider.GetUtcNow().UtcDateTime < context.DeadlineUtc);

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
            : JobStepResult.Continue(afterVariantIdentifier.ToString(CultureInfo.InvariantCulture), variantCount, 0, null, summary);
    }

    /// <summary>The last variant of the previous step; 0 at the start of a run. Unreadable state is an error, not a silent restart.</summary>
    private static int ParsePosition(string? savedState)
    {
        if (string.IsNullOrWhiteSpace(savedState))
        {
            return 0;
        }

        return int.TryParse(savedState, NumberStyles.None, CultureInfo.InvariantCulture, out var position)
            ? position
            : throw new InvalidOperationException("The saved state of HistoryBackcastJob is not a variant identifier.");
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{JobName}: {VariantCount} variants, {DayCount} backcast days written.")]
    private partial void LogStep(string jobName, int variantCount, int dayCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{JobName}: {UnconvertedCount} prices left out, no exchange rate of their day or the {MaximumRateAgeDays} days before.")]
    private partial void LogUnconverted(string jobName, int unconvertedCount, int maximumRateAgeDays);
}
