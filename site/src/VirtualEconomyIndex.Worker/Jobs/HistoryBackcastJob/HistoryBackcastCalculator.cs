using System.Globalization;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;

/// <summary>
/// Turns the imported prices of some variants into their <c>Backcast</c> days. <see cref="HistoryBackcastJob"/> does it for every
/// changed variant; a job that has just written the prices of a variant can do it at once, so that its graph does not wait.
/// </summary>
public sealed class HistoryBackcastCalculator(
    IHistoryBackcastStore store,
    IOptions<HistoryBackcastJobOptions> options,
    TimeProvider timeProvider)
{
    /// <summary>Raise this when the code of <see cref="HistoryBackcastSeries"/> gives other prices with the same settings.</summary>
    private const int CalculationVersion = 5;

    private IReadOnlyDictionary<string, IReadOnlyList<(DateOnly Date, decimal UnitsPerUnitedStatesDollar)>>? exchangeRates;

    /// <summary>Everything that decides which prices a series gives.</summary>
    public string CalculationKey { get; } = CreateCalculationKey(options.Value);

    /// <summary>True until every variant has been calculated with the current settings.</summary>
    public async Task<bool> IsRecalculationPendingAsync(CancellationToken cancellationToken) =>
        !string.Equals(await store.ReadCalculationKeyAsync(cancellationToken).ConfigureAwait(false), CalculationKey, StringComparison.Ordinal);

    /// <summary>
    /// Writes the days of <paramref name="variants"/>. When <paramref name="recalculates"/> is true, our own prices from before
    /// <c>HistoryBackcast:OwnPricesFromUtc</c> are removed first, and nothing of an earlier calculation stays behind.
    /// </summary>
    public async Task<HistoryBackcastResult> CalculateAsync(IReadOnlyList<int> variants, bool recalculates, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(variants);
        if (variants.Count == 0)
        {
            return new HistoryBackcastResult(0, 0);
        }

        var settings = options.Value;
        var sourceNames = settings.SourcePriority.ToList();
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var fromDate = today.AddDays(-settings.MaximumDays);
        exchangeRates ??= await store.ReadExchangeRatesAsync(cancellationToken).ConfigureAwait(false);
        if (recalculates && settings.OwnPricesFromUtc is { } ownPricesFrom)
        {
            await store.DeleteOwnPricesBeforeAsync(variants, ownPricesFrom.UtcDateTime, cancellationToken).ConfigureAwait(false);
        }

        var firstOwnCloses = await store.ReadFirstOwnClosesAsync(variants, cancellationToken).ConfigureAwait(false);
        var points = (await store.ReadSourcePointsAsync(sourceNames, variants, fromDate, cancellationToken).ConfigureAwait(false))
            .ToLookup(point => point.VariantIdentifier);
        var unconvertedCount = 0;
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
            else if (recalculates && unconverted == 0)
            {
                // No source fits any more: what an earlier calculation wrote does not stay behind.
                firstDays[variant] = today;
            }
        }

        await store.DeleteEarlierBackcastAsync(firstDays, fromDate, cancellationToken).ConfigureAwait(false);
        await store.UpsertAsync(days, settings.WriteBatchSize, cancellationToken).ConfigureAwait(false);
        return new HistoryBackcastResult(days.Count, unconvertedCount);
    }

    private static string CreateCalculationKey(HistoryBackcastJobOptions settings) => string.Create(
        CultureInfo.InvariantCulture,
        $"{CalculationVersion};{string.Join(',', settings.SourcePriority)};{settings.MedianSaleWindowDays};{settings.AverageSaleWindowDays};{settings.MinimumNeighbourPrices};{settings.MaximumOutlierFactor};{settings.OutlierNeighbourPrices};{settings.MaximumGapDays};{settings.MinimumPriceDays};{settings.MinimumShareOfDaysPercent};{settings.MaximumRateAgeDays};{settings.MaximumAnchorDistanceDays};{settings.MaximumScaleFactor};{settings.OwnPricesFromUtc?.UtcDateTime:s}")
        + string.Concat(settings.SourceRules.OrderBy(rule => rule.Key, StringComparer.Ordinal).Select(rule => string.Create(
            CultureInfo.InvariantCulture, $";{rule.Key}:{rule.Value.WindowDays}:{rule.Value.MaximumAnchorDistanceDays}")));
}

/// <summary>What one calculation wrote, and how many prices it left out because no exchange rate was near their day.</summary>
public sealed record HistoryBackcastResult(int DayCount, int UnconvertedCount);
