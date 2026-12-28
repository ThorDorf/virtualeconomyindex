using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;

/// <summary>The <c>DailyRollup</c> configuration section, with its defaults in <c>Configuration/Worker.DailyRollupJob.json</c>.</summary>
public sealed class DailyRollupOptions
{
    public const string SectionName = "DailyRollup";

    /// <summary>The width of the range of variant identifiers one statement writes the daily rows and closes of.</summary>
    [Range(1, 1_000_000)]
    public int VariantsPerStatement { get; set; } = 5000;
}
