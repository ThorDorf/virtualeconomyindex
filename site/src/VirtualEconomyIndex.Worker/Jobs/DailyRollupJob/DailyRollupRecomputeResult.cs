namespace VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;

/// <summary>What <see cref="DailyRollupRecomputer.RecomputeUntilAsync"/> did.</summary>
/// <param name="DayCount">Days finished by this call.</param>
/// <param name="RowCount">Sum of the row counts MySQL reported for both tables.</param>
/// <param name="NextDate">The first day not yet finished; later than the end of the range when <see cref="IsComplete"/>.</param>
/// <param name="NextVariant">The first variant of <paramref name="NextDate"/> not yet recomputed.</param>
/// <param name="IsComplete">True when every day of the range was recomputed.</param>
public sealed record DailyRollupRecomputeResult(int DayCount, int RowCount, DateOnly NextDate, int NextVariant, bool IsComplete);
