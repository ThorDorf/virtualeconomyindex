namespace VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob;

/// <summary>The reads and writes of <see cref="IndexCalculationRunner"/>.</summary>
internal interface IIndexCalculationStore
{
    /// <summary>Every index with <c>status</c> <c>Live</c>, in identifier order.</summary>
    Task<IReadOnlyList<LiveIndexRow>> ReadLiveIndexesAsync(CancellationToken cancellationToken);

    /// <summary>The current constituents of one index with their prices, in position order.</summary>
    Task<IReadOnlyList<ConstituentPriceRow>> ReadConstituentPricesAsync(short indexIdentifier, DateOnly asOfDate, CancellationToken cancellationToken);

    /// <summary>
    /// In one transaction: upserts the <c>Hourly</c> <c>index_values</c> row of the period (<c>is_final</c> 0) and sets
    /// <c>indexes.current_value</c> and <c>current_value_at_utc</c> unless a later value is already stored. Returns true when the
    /// stored value, coverage, constituent count or current value changed, so that the caller writes the cache tag only then.
    /// </summary>
    Task<bool> WriteHourlyValueAsync(HourlyIndexValue value, CancellationToken cancellationToken);

    /// <summary>Deletes the <c>Daily</c> values of one index before <paramref name="firstCloseDate"/>. Returns true when there were any.</summary>
    Task<bool> DeleteDailyClosesBeforeAsync(short indexIdentifier, DateOnly firstCloseDate, CancellationToken cancellationToken);

    /// <summary>The newest final daily close of one index, or null.</summary>
    Task<decimal?> ReadNewestFinalCloseAsync(short indexIdentifier, CancellationToken cancellationToken);

    /// <summary>Sets <c>indexes.previous_close_value</c>; null shows no change. Returns true when it was different.</summary>
    Task<bool> SetPreviousCloseAsync(short indexIdentifier, decimal? previousClose, CancellationToken cancellationToken);
}
