namespace VirtualEconomyIndex.Worker.Jobs.HourlyRollupJob;

/// <summary>What <see cref="HourlyRollupRecomputer.RecomputeUntilAsync"/> did.</summary>
/// <param name="BucketCount">Hour buckets recomputed by this call.</param>
/// <param name="RowCount">Sum of the row counts MySQL reported for those buckets.</param>
/// <param name="NextHourUtc">The first hour bucket not yet recomputed; later than the end of the range when <see cref="IsComplete"/>.</param>
/// <param name="NextVariant">The first variant of <paramref name="NextHourUtc"/> not yet recomputed.</param>
/// <param name="IsComplete">True when every bucket of the range was recomputed.</param>
public sealed record HourlyRollupRecomputeResult(int BucketCount, int RowCount, DateTime NextHourUtc, int NextVariant, bool IsComplete);
