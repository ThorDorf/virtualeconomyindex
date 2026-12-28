namespace VirtualEconomyIndex.Worker.Jobs.HourlyRollupJob;

/// <summary>What <c>HourlyRollupJob</c> saves between the steps of one run (the range is fixed when the run starts).</summary>
/// <param name="FromHourUtc">First bucket of the run.</param>
/// <param name="ToHourUtc">Last bucket of the run: the hour in which the run started.</param>
/// <param name="NextHourUtc">First bucket not yet recomputed.</param>
/// <param name="BucketCount">Buckets recomputed so far in this run.</param>
/// <param name="RowCount">Rows affected so far in this run.</param>
/// <param name="NextVariant">First variant of <paramref name="NextHourUtc"/> not yet recomputed.</param>
/// <param name="NextReferenceVariant">First variant whose reference price is not yet archived, or null when all are.</param>
/// <param name="ReferencePriceRowCount">Rows of reference prices affected so far in this run.</param>
public sealed record HourlyRollupJobState(
    DateTime FromHourUtc,
    DateTime ToHourUtc,
    DateTime NextHourUtc,
    int BucketCount,
    int RowCount,
    int NextVariant = 1,
    int? NextReferenceVariant = 1,
    int ReferencePriceRowCount = 0);
