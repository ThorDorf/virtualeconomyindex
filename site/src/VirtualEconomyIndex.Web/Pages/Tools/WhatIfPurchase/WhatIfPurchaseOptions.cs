using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Tools.WhatIfPurchase;

/// <summary>The settings of the tool "What if you had bought it?", with their values in <c>Configuration/Web.ToolsWhatIfPurchase.json</c>.</summary>
public sealed class WhatIfPurchaseOptions
{
    public const string SectionName = "Tools:WhatIfPurchase";

    /// <summary>How many days back a purchase can lie. The free history is 90 days, and a year in this tool (decision MON-1).</summary>
    [Range(30, 3650)]
    public int MaximumDays { get; set; }

    /// <summary>The amount the page opens with and every example uses, for a game that names none.</summary>
    [Range(1, 100_000_000)]
    public long DefaultAmountCents { get; set; }

    /// <summary>The amounts a visitor can choose, in cents, for a game that names none.</summary>
    [MinLength(1)]
    public IList<long> AmountsCents { get; } = [];

    /// <summary>The periods a visitor can choose, in days; each has a text <c>Period{days}</c>.</summary>
    [MinLength(1)]
    public IList<int> PeriodDays { get; } = [];

    /// <summary>A change from one day to the next above this is taken for a wrong price, and the page does not open with it.</summary>
    [Range(typeof(decimal), "1", "10000")]
    public decimal MaximumDailyChangePercent { get; set; } = 50m;

    /// <summary>The games that have the tool, by game slug: those whose price history goes back months.</summary>
    [MinLength(1)]
    public IDictionary<string, WhatIfPurchaseGameOptions> Games { get; } = new Dictionary<string, WhatIfPurchaseGameOptions>(StringComparer.Ordinal);

    /// <summary>How many of the most valuable items of a game are tried after its well-known ones.</summary>
    [Range(0, 30)]
    public int ValuableOpeningItems { get; set; } = 6;

    /// <summary>The page opens with the first of them that has a price this many days ago.</summary>
    [Range(1, 3650)]
    public int OpeningHistoryDays { get; set; } = 330;

    /// <summary>How many risen and how many fallen items the start page shows.</summary>
    [Range(1, 10)]
    public int ExamplesPerDirection { get; set; }
}
