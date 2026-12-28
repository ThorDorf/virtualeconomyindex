#pragma warning disable IDE0130 // Namespace is the project plus the area folder only (task convention 1).
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

/// <summary>
/// Turns hourly rollups into daily rollups, which are kept forever (data model section 3, "Daily rollup").
/// </summary>
public interface IDailyRollupWriter
{
    /// <summary>
    /// Recomputes the daily rollup of every (variant, marketplace, day) of the variants from <paramref name="firstVariant"/> to
    /// <paramref name="lastVariant"/> (both included) that has at least one hourly row on a day from
    /// <paramref name="fromDate"/> to <paramref name="toDateInclusive"/>. The day is the calendar day in Coordinated
    /// Universal Time. Runs exactly one SQL statement; running it twice leaves the same rows. A day without hourly
    /// rows gets no row.
    /// </summary>
    /// <returns>The number of rows MySQL reports as affected (1 per inserted row, 2 per changed row, 0 per unchanged row).</returns>
    Task<int> RollUpAsync(DateOnly fromDate, DateOnly toDateInclusive, int firstVariant, int lastVariant, CancellationToken cancellationToken);
}
