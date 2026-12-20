using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob;

/// <summary>
/// The one key of the section <c>Freshness</c> that <see cref="DataQualityMonitorJob"/> reads (architecture section 8). The
/// Web project binds the whole section for display; the Worker cannot reference it, so this class binds the same key.
/// </summary>
public sealed class DataQualityFreshnessOptions
{
    public const string SectionName = "Freshness";

    /// <summary><c>Freshness:StaleAfterMinutes</c>: a summary last seen longer ago than this is not fresh (default 360).</summary>
    [Range(1, int.MaxValue)]
    public int StaleAfterMinutes { get; set; } = 360;
}
