using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJobChanges;

/// <summary>
/// <c>ReferencePrice:ChangeRules:{gameSlug}</c>: what an item of a game needs before its change is shown. On a player market one offer
/// replaces another, and the price of an item that hardly anyone buys then changes by hundreds of percent without any news in it.
/// </summary>
public sealed class ReferencePriceChangeRuleOptions
{
    /// <summary>The days with published trades in the last 30.</summary>
    [Range(0, 30)]
    public int MinimumTradedDays { get; set; }

    /// <summary>The marketplaces behind the current price.</summary>
    [Range(1, 100)]
    public int MinimumMarketplaces { get; set; } = 1;

    /// <summary>A rise above this many percent comes from the offers, not from the market, and is not shown.</summary>
    [Range(1, 100000)]
    public int MaximumChangePercent { get; set; } = 100000;
}
