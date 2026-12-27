using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJobChanges;

/// <summary>
/// The key of the section <c>ReferencePrice</c> that <see cref="ReferencePriceChangeStep"/> adds to the keys of
/// <c>ReferencePriceJob</c> (architecture section 8).
/// </summary>
public sealed class ReferencePriceChangesOptions
{
    public const string SectionName = "ReferencePrice";

    /// <summary>
    /// <c>ReferencePrice:ChangeRefreshMinutes</c>: the changes and the liquidity score of every priced variant are recalculated
    /// when the last full refresh is older than this, because the changes move with time even when prices do not (default 60).
    /// </summary>
    [Range(1, 10080)]
    public int ChangeRefreshMinutes { get; set; } = 60;

    /// <summary><c>ReferencePrice:ChangeRules</c>: by game slug, what an item needs before its change is shown; other games have no such rule.</summary>
    public Dictionary<string, ReferencePriceChangeRuleOptions> ChangeRules { get; } = new(StringComparer.Ordinal);

    /// <summary><c>ReferencePrice:PriceMethods</c>: by game slug, the present way of choosing a price; the changes of other games are always shown.</summary>
    public Dictionary<string, PriceMethodOptions> PriceMethods { get; } = new(StringComparer.Ordinal);

    /// <summary><c>ReferencePrice:PriceMethodSettlingMinutes</c>: how long a new method needs until every price is chosen by it, whole hours of the archive included.</summary>
    [Range(0, 1440)]
    public int PriceMethodSettlingMinutes { get; set; } = 120;

    /// <summary>
    /// <c>ReferencePrice:PriceMethodGraphsMinutes</c>: how long after a new method no change of 7 or 30 days is shown, because
    /// HistoryBackcastJob first has to bring the imported prices to the level of the new ones.
    /// </summary>
    [Range(0, 10_080)]
    public int PriceMethodGraphsMinutes { get; set; } = 360;
}
