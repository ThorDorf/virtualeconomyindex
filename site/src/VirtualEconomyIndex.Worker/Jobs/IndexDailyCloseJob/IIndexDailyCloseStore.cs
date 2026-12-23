namespace VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

/// <summary>The reads and writes of <see cref="IndexDailyCloseCalculator"/>.</summary>
public interface IIndexDailyCloseStore
{
    Task<IReadOnlyList<CloseIndexRow>> ReadIndexesAsync(CancellationToken cancellationToken);

    /// <summary>The current constituents (<c>effective_to_date</c> null) with their newest close on or before <paramref name="day"/>.</summary>
    Task<IReadOnlyList<ConstituentCloseRow>> ReadConstituentsAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken);

    /// <summary>The <c>Hourly</c> values of <paramref name="day"/> in time order.</summary>
    Task<IReadOnlyList<decimal>> ReadHourlyValuesAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken);

    Task<StoredDailyClose?> ReadDailyCloseAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken);

    /// <summary>The newest final <c>Daily</c> value before <paramref name="day"/>.</summary>
    Task<decimal?> ReadPreviousFinalCloseAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken);

    /// <summary>The provisional <c>Daily</c> rows from <paramref name="fromDay"/> up to the day before <paramref name="day"/>.</summary>
    Task<IReadOnlyList<ProvisionalDailyClose>> ReadProvisionalClosesAsync(short indexIdentifier, DateOnly fromDay, DateOnly day, CancellationToken cancellationToken);

    /// <summary>Makes the provisional <c>Daily</c> rows from <paramref name="fromDay"/> up to the day before <paramref name="day"/> final.</summary>
    Task ConfirmClosesAsync(short indexIdentifier, DateOnly fromDay, DateOnly day, CancellationToken cancellationToken);

    /// <summary>Displayed marketplaces with a summary seen at or after <paramref name="seenSinceUtc"/>.</summary>
    Task<int> CountLiveMarketplacesAsync(DateTime seenSinceUtc, bool isInGameExchange, CancellationToken cancellationToken);

    /// <summary>The close of each variant on <paramref name="day"/> (variants without one are absent).</summary>
    Task<IReadOnlyDictionary<int, decimal>> ReadClosesAsync(IReadOnlyCollection<int> variantIdentifiers, DateOnly day, CancellationToken cancellationToken);

    /// <summary>True when a constituent row with this <c>effective_from_date</c> exists.</summary>
    Task<bool> HasConstituentsFromAsync(short indexIdentifier, DateOnly effectiveFromDate, CancellationToken cancellationToken);

    /// <summary>Upserts the <c>Daily</c> row unless a final row exists; on a final row also sets <c>indexes.previous_close_value</c>.</summary>
    Task UpsertDailyCloseAsync(DailyCloseRow row, CancellationToken cancellationToken);

    /// <summary>
    /// In one transaction: ends the current rows of <paramref name="endedVariants"/> with <c>effective_to_date</c> = <paramref name="day"/>,
    /// updates units, weight and position of <paramref name="updated"/> current rows, inserts <paramref name="inserted"/>, sets
    /// the divisor and, when <paramref name="makeLive"/>, <c>status</c> <c>Live</c> and <paramref name="day"/>, the day
    /// that closes at the base value, as <c>base_date</c>.
    /// </summary>
    Task ChangeConstituentsAsync(
        short indexIdentifier,
        DateOnly day,
        IReadOnlyCollection<int> endedVariants,
        IReadOnlyList<ConstituentWrite> updated,
        IReadOnlyList<ConstituentWrite> inserted,
        decimal divisor,
        bool makeLive,
        CancellationToken cancellationToken);
}
