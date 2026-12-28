namespace VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;

/// <summary>The reads and writes of <see cref="HistoryBackcastJob"/>.</summary>
public interface IHistoryBackcastStore
{
    /// <summary>
    /// The next variants, in identifier order, whose newest day from one of the sources was imported at or after
    /// <paramref name="importedSinceUtc"/>, or whose first own close is new or has become final since that day, or is more than
    /// <paramref name="maximumLevelFactor"/> times above or below the imported day before it; every variant with a series when it is null.
    /// Only up to <paramref name="lastVariantIdentifier"/>: looking for changes among all variants takes longer than one statement may.
    /// </summary>
    Task<IReadOnlyList<int>> ReadChangedVariantsAsync(
        IReadOnlyList<string> sourceNames,
        int afterVariantIdentifier,
        int lastVariantIdentifier,
        DateTime? importedSinceUtc,
        DateOnly today,
        decimal maximumLevelFactor,
        int batchSize,
        CancellationToken cancellationToken);

    /// <summary>The highest variant identifier; 0 without variants.</summary>
    Task<int> ReadLastVariantAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Removes the hourly and daily reference prices of our own from before <paramref name="fromUtc"/>. The day of
    /// <paramref name="fromUtc"/> keeps its close, which also becomes its open, high and low. Null for
    /// <paramref name="variantIdentifiers"/> means every variant, and then also removes the market values of that time.
    /// </summary>
    Task DeleteOwnPricesBeforeAsync(IReadOnlyList<int>? variantIdentifiers, DateTime fromUtc, CancellationToken cancellationToken);

    /// <summary>The first <c>Archive</c> close of each variant that has one.</summary>
    Task<IReadOnlyDictionary<int, FirstOwnClose>> ReadFirstOwnClosesAsync(IReadOnlyList<int> variantIdentifiers, CancellationToken cancellationToken);

    /// <summary>The imported prices of the variants from <paramref name="fromDate"/> on.</summary>
    Task<IReadOnlyList<BackcastSourcePoint>> ReadSourcePointsAsync(
        IReadOnlyList<string> sourceNames,
        IReadOnlyList<int> variantIdentifiers,
        DateOnly fromDate,
        CancellationToken cancellationToken);

    /// <summary>The units of each currency per United States dollar, by currency code, in date order; an empty list for a game's own currency, which is never converted (decision URL-3).</summary>
    Task<IReadOnlyDictionary<string, IReadOnlyList<(DateOnly Date, decimal UnitsPerUnitedStatesDollar)>>> ReadExchangeRatesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Upserts the days with <c>history_basis</c> <c>Backcast</c>. A stored row with basis <c>Archive</c> keeps every value.
    /// </summary>
    Task UpsertAsync(IReadOnlyList<BackcastDay> days, int batchSize, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes the <c>Backcast</c> days of each variant from <paramref name="fromDate"/> to the day before its given first day: they came
    /// from another source, at another level.
    /// </summary>
    Task DeleteEarlierBackcastAsync(IReadOnlyDictionary<int, DateOnly> firstDays, DateOnly fromDate, CancellationToken cancellationToken);

    /// <summary>The rules all stored backcast days were calculated with; null before the first complete run.</summary>
    Task<string?> ReadCalculationKeyAsync(CancellationToken cancellationToken);

    Task WriteCalculationKeyAsync(string calculationKey, DateTime nowUtc, CancellationToken cancellationToken);
}
