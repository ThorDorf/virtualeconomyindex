using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Tools.WhatIfPurchase;

/// <summary>The settings of the tool "What if you had bought it?", with their values in <c>Configuration/Web.ToolsWhatIfPurchase.json</c>.</summary>
public sealed class WhatIfPurchaseOptions
{
    public const string SectionName = "Tools:WhatIfPurchase";

    /// <summary>How many days back a purchase can lie. The free history is 90 days, and a year in this tool (decision MON-1).</summary>
    [Range(30, 3650)]
    public int MaximumDays { get; set; }

    /// <summary>The amount the form starts with and every example uses.</summary>
    [Range(1, 100_000_000)]
    public long DefaultAmountCents { get; set; }

    /// <summary>How many risen and how many fallen items the start page shows.</summary>
    [Range(1, 10)]
    public int ExamplesPerDirection { get; set; }
}
