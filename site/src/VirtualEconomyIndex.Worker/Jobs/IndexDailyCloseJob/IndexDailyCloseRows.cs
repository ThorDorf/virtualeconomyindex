namespace VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

/// <summary>One <c>indexes</c> row as the daily close reads it.</summary>
internal sealed record CloseIndexRow(
    short Identifier,
    string Slug,
    string ConfigurationKey,
    string Status,
    decimal Divisor,
    decimal BaseValue,
    DateOnly BaseDate);

/// <summary>
/// One current constituent (<c>effective_to_date</c> null) with what the close of a day needs: the <c>reference_price_daily</c>
/// close of the day (null when there is none), the newest <c>reference_price_hourly</c> row before the end of the day (written
/// only when the price changed, so it tells whether the variant had a price at the close and since when it has none), and the
/// <c>reference_prices</c> row, used when no hourly row is that old.
/// </summary>
internal sealed record ConstituentCloseRow(
    int VariantIdentifier,
    decimal Units,
    decimal Weight,
    short Position,
    decimal? ClosePrice,
    DateTime? LastHourlyBucketUtc,
    bool LastHourlyHasPrice,
    bool HasReferencePriceRow,
    bool HasCurrentReferencePrice,
    DateTime? ReferencePriceChangedAtUtc);

/// <summary>The stored daily row of one index and day.</summary>
internal sealed record StoredDailyClose(decimal Value, bool IsFinal);

/// <summary>The daily row to store (<c>granularity</c> <c>Daily</c>, <c>period_start_utc</c> = 00:00 of the day).</summary>
internal sealed record DailyCloseValue(
    short IndexIdentifier,
    DateTime PeriodStartUtc,
    decimal Value,
    decimal OpenValue,
    decimal HighValue,
    decimal LowValue,
    decimal CoveragePercent,
    short ConstituentCount,
    bool IsFinal);

/// <summary>One <c>index_constituents</c> row to write: after a removal (updated in place) or a rebalance (inserted).</summary>
internal sealed record ConstituentChange(int VariantIdentifier, decimal Units, decimal Weight, short Position);
