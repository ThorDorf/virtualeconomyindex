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
}
