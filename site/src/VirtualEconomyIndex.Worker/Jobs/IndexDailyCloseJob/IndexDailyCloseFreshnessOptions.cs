using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

/// <summary>
/// The one key of the section <c>Freshness</c> the quality gate reads (architecture section 8). The section is defined by the
/// Data and Web fragments; this class only binds the key it needs.
/// </summary>
public sealed class IndexDailyCloseFreshnessOptions
{
    public const string SectionName = "Freshness";

    /// <summary><c>Freshness:StaleAfterMinutes</c>: a marketplace counts as live when a summary was seen within this many minutes of the close (default 360).</summary>
    [Range(1, int.MaxValue)]
    public int StaleAfterMinutes { get; set; } = 360;
}
