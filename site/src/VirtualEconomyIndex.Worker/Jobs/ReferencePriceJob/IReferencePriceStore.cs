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

    /// <summary>The prices of the range as they are stored now, before the new ones are written.</summary>
    Task<IReadOnlyDictionary<int, decimal>> ReadStoredPricesAsync(int firstVariantIdentifier, int lastVariantIdentifier, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes the hourly prices and daily closes of the variants, which an earlier price rule made wrong, after copying them to the tables
    /// <c>reference_price_hourly_before_rule_2</c> and <c>reference_price_daily_before_rule_2</c> in the same transaction. Without a complete copy
    /// nothing is deleted. Call it before the new prices are written: a repeated run finds what to correct by comparing with the stored ones.
    /// </summary>
    Task RemoveOwnPricesAsync(IReadOnlyCollection<ReferencePriceRow> corrected, DateTime nowUtc, CancellationToken cancellationToken);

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
