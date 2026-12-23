using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

/// <summary>
/// The quality gate of a daily close, section <c>Distribution:QualityGate</c> (architecture section 8; traffic playbook section
/// 3.1). A close that meets the first three keys is final; otherwise it is provisional. A larger move becomes final once
/// <see cref="ConfirmingCloses"/> further closes agree with it (task ING-073).
/// </summary>
public sealed class IndexDailyCloseJobOptions
{
    public const string SectionName = "Distribution:QualityGate";

    /// <summary><c>MinimumPricedConstituentPercent</c>: coverage of the close (default 90).</summary>
    [Range(0, 100)]
    public decimal MinimumPricedConstituentPercent { get; set; } = 90m;

    /// <summary><c>MinimumLiveMarketplaces</c>: displayed marketplaces with a summary seen within <c>Freshness:StaleAfterMinutes</c> (default 3).</summary>
    [Range(0, 100)]
    public int MinimumLiveMarketplaces { get; set; } = 3;

    /// <summary><c>MaximumAbsoluteDailyChangePercent</c>: the largest change against the previous final close (default 8).</summary>
    [Range(0, 1000)]
    public decimal MaximumAbsoluteDailyChangePercent { get; set; } = 8m;

    /// <summary><c>ConfirmingCloses</c>: the closes on the following days that must stay at the new level before a larger move is accepted (default 2).</summary>
    [Range(1, 30)]
    public int ConfirmingCloses { get; set; } = 2;
}
