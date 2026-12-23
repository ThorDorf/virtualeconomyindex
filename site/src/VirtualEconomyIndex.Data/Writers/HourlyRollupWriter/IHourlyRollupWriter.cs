#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (DAT conventions, rule 1).
namespace VirtualEconomyIndex.Data.Writers;

/// <summary>
/// Turns raw observations into hourly rollups and records the hourly reference price (data model sections 2.2 and 3).
/// Each method runs exactly one set-based, idempotent SQL statement; choosing the range and the schedule is the work of
/// <c>HourlyRollupJob</c> (architecture section 4.2).
/// </summary>
public interface IHourlyRollupWriter
{
    /// <summary>
    /// Recomputes <c>price_rollups_hourly</c> from <c>price_observations</c> for every (variant, marketplace, hour) with
    /// at least one observation in <c>[fromHourUtc, toHourExclusiveUtc)</c>, by upsert. Both arguments must be whole hours
    /// in Coordinated Universal Time and <paramref name="fromHourUtc"/> must be earlier than <paramref name="toHourExclusiveUtc"/>.
    /// </summary>
    /// <returns>The row count MySQL reports for the upsert.</returns>
    Task<int> RollUpAsync(DateTime fromHourUtc, DateTime toHourExclusiveUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Copies into <c>reference_price_hourly</c>, at the hour of its last change, every reference price whose price last
    /// changed in <c>[fromHourUtc, toHourExclusiveUtc)</c>, by upsert. Both must be whole hours in Coordinated Universal Time.
    /// </summary>
    /// <returns>The row count MySQL reports for the upsert.</returns>
    Task<int> SnapshotReferencePricesAsync(DateTime fromHourUtc, DateTime toHourExclusiveUtc, CancellationToken cancellationToken);
}
