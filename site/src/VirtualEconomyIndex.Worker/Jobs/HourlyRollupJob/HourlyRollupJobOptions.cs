using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.HourlyRollupJob;

/// <summary>
/// The setting <c>HourlyRollupJob</c> reads outside its own schedule (<c>Jobs:HourlyRollupJob</c>): how many days of raw
/// observations exist, which is how far back the first run recomputes (DATA-2, architecture section 8).
/// </summary>
public sealed class HourlyRollupJobOptions
{
    /// <summary>The configuration section that holds <see cref="RawObservationDays"/>; the retention job owns its other keys.</summary>
    public const string SectionName = "Retention";

    /// <summary><c>Retention:RawObservationDays</c>: days the raw observations are kept (default 14).</summary>
    [Range(1, 3650)]
    public int RawObservationDays { get; set; } = 14;
}
