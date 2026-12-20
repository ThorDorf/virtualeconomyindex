using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

/// <summary>
/// The quality gate of the daily close, <c>Distribution:QualityGate</c> (architecture section 8; growth playbook section 3.1). A close
/// that meets all three keys is stored as final; otherwise it is stored as provisional until the owner approves it (a GRO task).
/// </summary>
public sealed class IndexDailyCloseJobOptions
{
    public const string SectionName = "Distribution:QualityGate";

    /// <summary><c>MinimumPricedConstituentPercent</c>: the share of constituents with a reference price at the close (default 90).</summary>
    [Range(0, 100)]
    public int MinimumPricedConstituentPercent { get; set; } = 90;

    /// <summary><c>MinimumLiveMarketplaces</c>: marketplaces with a summary seen within <c>Freshness:StaleAfterMinutes</c> (default 3).</summary>
    [Range(0, int.MaxValue)]
    public int MinimumLiveMarketplaces { get; set; } = 3;

    /// <summary><c>MaximumAbsoluteDailyChangePercent</c>: the largest absolute change against the previous final close (default 8).</summary>
    [Range(0, int.MaxValue)]
    public int MaximumAbsoluteDailyChangePercent { get; set; } = 8;
}
