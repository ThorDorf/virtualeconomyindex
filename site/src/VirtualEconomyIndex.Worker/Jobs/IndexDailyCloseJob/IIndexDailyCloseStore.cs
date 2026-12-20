namespace VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

/// <summary>The reads and writes of <see cref="IndexDailyCloseCalculator"/> and <see cref="IndexDailyCloseJob"/>.</summary>
internal interface IIndexDailyCloseStore
{
    /// <summary>The identifiers of every index with <c>status</c> <c>Live</c> or <c>Draft</c> (a draft can be constituted), in identifier order.</summary>
    Task<IReadOnlyList<short>> ReadIndexIdentifiersToCloseAsync(CancellationToken cancellationToken);

    /// <summary>One index; null when it does not exist.</summary>
    Task<CloseIndexRow?> ReadIndexAsync(short indexIdentifier, CancellationToken cancellationToken);

    /// <summary>The current constituents of one index with their prices of <paramref name="day"/>, in position order.</summary>
    Task<IReadOnlyList<ConstituentCloseRow>> ReadCurrentConstituentsAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken);

    /// <summary>The stored <c>Daily</c> row of <paramref name="day"/>; null when there is none.</summary>
    Task<StoredDailyClose?> ReadDailyCloseAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken);

    /// <summary>The newest final <c>Daily</c> value before <paramref name="day"/>; null when there is none.</summary>
    Task<decimal?> ReadPreviousFinalCloseAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken);

    /// <summary>The <c>Hourly</c> values of <paramref name="day"/> in time order.</summary>
    Task<IReadOnlyList<decimal>> ReadHourlyValuesAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken);

    /// <summary>The number of marketplaces with at least one listing summary seen at or after <paramref name="seenSinceUtc"/>.</summary>
    Task<int> CountLiveMarketplacesAsync(DateTime seenSinceUtc, CancellationToken cancellationToken);

    /// <summary>
    /// In one transaction: upserts the <c>Daily</c> row unless the stored row is final, and on a final close sets
    /// <c>indexes.previous_close_value</c> when no later final close exists. Returns false, and changes nothing, when the stored
    /// row is already final.
    /// </summary>
    Task<bool> WriteDailyCloseAsync(DailyCloseValue close, CancellationToken cancellationToken);

    /// <summary>
    /// In one transaction: sets <c>effective_to_date</c> to <paramref name="day"/> on the current rows of <paramref name="removedVariantIdentifiers"/>,
    /// updates units, weight and position of the <paramref name="remaining"/> current rows, and sets the divisor.
    /// </summary>
    Task RemoveConstituentsAsync(
        short indexIdentifier,
        DateOnly day,
        IReadOnlyCollection<int> removedVariantIdentifiers,
        IReadOnlyList<ConstituentChange> remaining,
        decimal divisor,
        CancellationToken cancellationToken);

    /// <summary>The <c>reference_price_daily.close_price</c> of <paramref name="day"/> of each variant that has one above 0.</summary>
    Task<IReadOnlyDictionary<int, decimal>> ReadClosePricesAsync(IReadOnlyCollection<int> variantIdentifiers, DateOnly day, CancellationToken cancellationToken);

    /// <summary>True when the index has a constituent row with <c>effective_to_date</c> <paramref name="day"/>: its constituents changed at that close.</summary>
    Task<bool> HasConstituentsEndingOnAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken);

    /// <summary>True when the index has a constituent row with <c>effective_from_date</c> <paramref name="effectiveFromDate"/>.</summary>
    Task<bool> HasConstituentsFromAsync(short indexIdentifier, DateOnly effectiveFromDate, CancellationToken cancellationToken);

    /// <summary>
    /// In one transaction, unless a row with <c>effective_from_date</c> = <paramref name="day"/> + 1 already exists (then it returns
    /// false and changes nothing): closes the current rows with <c>effective_to_date</c> = <paramref name="day"/>, inserts
    /// <paramref name="constituents"/> from <paramref name="day"/> + 1, sets the divisor and, when <paramref name="makeLive"/>,
    /// <c>status</c> <c>Live</c>.
    /// </summary>
    Task<bool> ReplaceConstituentsAsync(
        short indexIdentifier,
        DateOnly day,
        IReadOnlyList<ConstituentChange> constituents,
        decimal divisor,
        bool makeLive,
        CancellationToken cancellationToken);
}
