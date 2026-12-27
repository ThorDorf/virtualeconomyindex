namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJobChanges;

/// <summary>
/// The set-based reads and the one bulk update of <see cref="ReferencePriceChangeStep"/>: one statement per input table for a
/// whole batch of variants.
/// </summary>
public interface IReferencePriceChangeStore
{
    /// <summary>The <c>reference_prices</c> row of each variant that has one.</summary>
    Task<IReadOnlyList<ReferencePriceCurrentRow>> ReadCurrentRowsAsync(IReadOnlyList<int> variantIdentifiers, CancellationToken cancellationToken);

    /// <summary>
    /// The newest <c>reference_price_hourly.price</c> at or before <paramref name="atOrBeforeUtc"/> of each variant; a variant
    /// with no such row, or one whose price is null, is absent.
    /// </summary>
    Task<IReadOnlyList<ReferencePriceHistoryRow>> ReadHourlyPricesAsync(
        IReadOnlyList<int> variantIdentifiers,
        DateTime atOrBeforeUtc,
        CancellationToken cancellationToken);

    /// <summary><c>reference_price_daily.close_price</c> of the given day for each variant that has one.</summary>
    Task<IReadOnlyList<ReferencePriceHistoryRow>> ReadDailyClosesAsync(
        IReadOnlyList<int> variantIdentifiers,
        DateOnly priceDate,
        CancellationToken cancellationToken);

    /// <summary>
    /// The closes after <paramref name="afterDate"/>, oldest first, of the variants that belong to a game with trading cards; the
    /// variants of every other game are absent.
    /// </summary>
    Task<IReadOnlyList<ReferencePriceHistoryRow>> ReadTradingCardClosesAsync(
        IReadOnlyList<int> variantIdentifiers,
        DateOnly afterDate,
        CancellationToken cancellationToken);

    /// <summary>
    /// The sum of <c>sales_count_last_24_hours</c> over the eligible summaries (the eligibility of <c>ReferencePriceJob</c>) of each
    /// variant where at least one eligible summary reports it.
    /// </summary>
    Task<IReadOnlyList<ReferencePriceVolumeRow>> ReadVolumesAsync(
        IReadOnlyList<int> variantIdentifiers,
        DateTime oldestSeenAtUtc,
        CancellationToken cancellationToken);

    /// <summary>By variant of the game, whether it is traded and offered as often as <paramref name="rule"/> asks; the variants of every other game are absent.</summary>
    Task<IReadOnlyDictionary<int, bool>> ReadTradedEnoughAsync(
        IReadOnlyList<int> variantIdentifiers,
        string gameSlug,
        ReferencePriceChangeRuleOptions rule,
        DateOnly tradedSince,
        CancellationToken cancellationToken);

    /// <summary>
    /// Since when the prices of the game are chosen by this version of the method. A version that is not the recorded one is recorded
    /// with <paramref name="sinceUtc"/>.
    /// </summary>
    Task<DateTime> RecordPriceMethodAsync(string gameSlug, int version, DateTime sinceUtc, CancellationToken cancellationToken);

    /// <summary>Those of the variants that belong to one of the games.</summary>
    Task<IReadOnlySet<int>> ReadVariantsOfGamesAsync(
        IReadOnlyList<int> variantIdentifiers,
        IReadOnlyCollection<string> gameSlugs,
        CancellationToken cancellationToken);

    /// <summary>One statement that sets the change columns and the liquidity score of every row.</summary>
    Task UpdateAsync(IReadOnlyList<ReferencePriceChangeRow> rows, CancellationToken cancellationToken);

    /// <summary>The variants that have a price and an identifier above <paramref name="afterVariantIdentifier"/>, ascending.</summary>
    Task<IReadOnlyList<int>> ReadPricedVariantsAsync(int afterVariantIdentifier, int batchSize, CancellationToken cancellationToken);

    /// <summary>When the changes of every priced variant were last refreshed; null when never.</summary>
    Task<DateTime?> ReadLastFullRefreshAsync(CancellationToken cancellationToken);

    /// <summary>Records the time of a full refresh.</summary>
    Task WriteLastFullRefreshAsync(DateTime refreshedAtUtc, CancellationToken cancellationToken);
}
