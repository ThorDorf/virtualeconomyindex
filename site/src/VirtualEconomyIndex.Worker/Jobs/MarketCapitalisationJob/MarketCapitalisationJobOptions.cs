using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.MarketCapitalisationJob;

/// <summary>The section <c>MarketCapitalisation</c> (task ING-033; product specification section 4).</summary>
public sealed class MarketCapitalisationJobOptions
{
    public const string SectionName = "MarketCapitalisation";

    /// <summary>
    /// <c>MarketCapitalisation:SupplyMedianDays</c>: the listed supply of a variant is the median of the daily listing totals
    /// of this many days, the last day included (default 7).
    /// </summary>
    [Range(1, 366)]
    public int SupplyMedianDays { get; set; } = 7;

    /// <summary>
    /// <c>MarketCapitalisation:MinimumMarketplaces</c>: a variant counts only when its reference price comes from at least this
    /// many marketplaces (default 2).
    /// </summary>
    [Range(1, 255)]
    public int MinimumMarketplaces { get; set; } = 2;

    /// <summary><c>MarketCapitalisation:BatchSize</c>: rows per upsert statement, at most 1,000 (TECH-3; default 1000).</summary>
    [Range(1, 1000)]
    public int BatchSize { get; set; } = 1000;

    /// <summary>
    /// <c>MarketCapitalisation:VariantsPerStatement</c>: the range of variant identifiers one statement reads the daily rows of
    /// (default 5000). The table is ordered by variant and holds a year for each, so one statement for a whole game takes too long.
    /// </summary>
    [Range(1, 1000000)]
    public int VariantsPerStatement { get; set; } = 5000;
}
