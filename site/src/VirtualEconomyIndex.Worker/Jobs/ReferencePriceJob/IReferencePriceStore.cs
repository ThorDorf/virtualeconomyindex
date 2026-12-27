namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

/// <summary>The database reads and writes of <see cref="ReferencePriceJob"/> (rule 4: set-based SQL through <c>MySqlDataSource</c>).</summary>
public interface IReferencePriceStore
{
    /// <summary>
    /// The next variants with at least one summary, in ascending order after <paramref name="afterVariantIdentifier"/>, at most
    /// <paramref name="batchSize"/>. With <paramref name="changedSinceUtc"/> only variants with a summary whose
    /// <c>last_changed_at_utc</c> or <c>last_seen_at_utc</c> is at or after it.
    /// </summary>
    Task<IReadOnlyList<int>> ReadVariantBatchAsync(
        int afterVariantIdentifier,
        DateTime? changedSinceUtc,
        int batchSize,
        CancellationToken cancellationToken);

    /// <summary>The eligible asks (<see cref="ReferencePriceAskRow"/>) of the variants from <paramref name="firstVariantIdentifier"/> to <paramref name="lastVariantIdentifier"/>.</summary>
    Task<IReadOnlyList<ReferencePriceAskRow>> ReadEligibleAsksAsync(
        int firstVariantIdentifier,
        int lastVariantIdentifier,
        DateTime oldestSeenAtUtc,
        CancellationToken cancellationToken);

    /// <summary>The newest <c>reference_price_daily.close_price</c> above 0 before <paramref name="beforeDate"/>, by variant, for the variants of the range.</summary>
    Task<IReadOnlyDictionary<int, decimal>> ReadPreviousDailyClosesAsync(
        int firstVariantIdentifier,
        int lastVariantIdentifier,
        DateOnly beforeDate,
        CancellationToken cancellationToken);

    /// <summary>
    /// Removes what an earlier price rule made too high: the hourly prices and daily closes above the highest believable price of the item, and such a
    /// price within a day whose close is right. The days scaled to a wrong first close go too. All rows are first copied to the tables
    /// <c>reference_price_hourly_before_rule_2</c> and <c>reference_price_daily_before_rule_2</c> in the same transaction; without a complete copy
    /// nothing changes.
    /// </summary>
    /// <param name="highestPrices">The highest price that is believable for the days before the rule, by variant.</param>
    /// <param name="nowUtc">The moment of the calculation.</param>
    /// <param name="cancellationToken">Cancels the work.</param>
    Task RemoveOwnPricesAsync(IReadOnlyDictionary<int, decimal> highestPrices, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>
    /// What players lately paid for the variants of the range, in the games of <c>ReferencePrice:SalePrices</c>: the middle of the medians that at
    /// least two marketplaces report, or else of the imported daily sales, or else the only median.
    /// </summary>
    Task<IReadOnlyDictionary<int, SalePrice>> ReadSalePricesAsync(
        int firstVariantIdentifier,
        int lastVariantIdentifier,
        DateTime oldestSeenAtUtc,
        DateOnly today,
        CancellationToken cancellationToken);

    /// <summary>
    /// Removes all own hourly prices and daily closes of the variants of which the present or any earlier own price is more than
    /// <paramref name="limitPercent"/> away from the new one, after copying them to the tables <c>reference_price_hourly_before_rule_2</c> and <c>reference_price_daily_before_rule_2</c> in the same
    /// transaction. Their imported days stay until HistoryBackcastJob, which sees that they are at another level, has brought them to the
    /// level of the new price; where it finds no fitting sales they stay as they are.
    /// </summary>
    Task RemoveOwnPricesOffSalesAsync(IReadOnlyDictionary<int, decimal> salePrices, int limitPercent, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Removes, after copying them in the same way, all own prices of the variants of which any own price is above its value in
    /// <paramref name="highestPrices"/>, the highest offer that counts beside the sales.
    /// </summary>
    Task RemoveOwnPricesOfFarOffersAsync(IReadOnlyDictionary<int, decimal> highestPrices, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>
    /// How our own earlier prices of every variant have been compared with the sales: 0 not yet, 1 those of the variants whose price comes from
    /// sales (<see cref="RemoveOwnPricesOffSalesAsync"/>), 2 also the others (<see cref="RemoveOwnPricesOfFarOffersAsync"/>).
    /// </summary>
    Task<int> ReadSalesCleaningVersionAsync(CancellationToken cancellationToken);

    Task WriteSalesCleaningVersionAsync(int version, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>The version of the price rule that the stored prices follow; 0 when none was written.</summary>
    Task<int> ReadRuleVersionAsync(CancellationToken cancellationToken);

    Task WriteRuleVersionAsync(int version, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>Upserts the rows by variant in one statement.</summary>
    Task UpsertAsync(IReadOnlyList<ReferencePriceRow> rows, CancellationToken cancellationToken);

    /// <summary>The number of <c>reference_prices</c> rows whose <c>price_changed_at_utc</c> equals <paramref name="changedAtUtc"/>.</summary>
    Task<int> CountChangedVariantsAsync(DateTime changedAtUtc, CancellationToken cancellationToken);

    /// <summary>The distinct items of those rows, at most <paramref name="limit"/>, in ascending order.</summary>
    Task<IReadOnlyList<ReferencePriceChangedItem>> ReadChangedItemsAsync(DateTime changedAtUtc, int limit, CancellationToken cancellationToken);

    /// <summary>The distinct games of those rows, in ascending order.</summary>
    Task<IReadOnlyList<short>> ReadChangedGamesAsync(DateTime changedAtUtc, CancellationToken cancellationToken);
}
