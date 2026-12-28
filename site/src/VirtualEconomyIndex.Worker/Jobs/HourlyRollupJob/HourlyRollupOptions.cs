using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.HourlyRollupJob;

/// <summary>The <c>HourlyRollup</c> configuration section, with its defaults in <c>Configuration/Worker.HourlyRollupJob.json</c>.</summary>
public sealed class HourlyRollupOptions
{
    public const string SectionName = "HourlyRollup";

    /// <summary>
    /// The width of the range of variant identifiers one statement reads. One statement for all variants took over 30 seconds
    /// from 25 December 2026 and was cut off in every run, so no hour was stored for three days.
    /// </summary>
    [Range(1, 1_000_000)]
    public int VariantsPerStatement { get; set; } = 5000;
}
