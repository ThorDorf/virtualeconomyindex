using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.VeiCs2CaseIndex;

/// <summary>The section <c>Indexes:Definitions:cs2-case-index:Rule</c> (task ING-038; product specification section 4.2).</summary>
public sealed class VeiCs2CaseIndexRuleOptions
{
    /// <summary>The slug of the index this rule selects for (product specification section 3.14).</summary>
    public const string IndexSlug = "cs2-case-index";

    /// <summary>The configuration path of the rule's section.</summary>
    public static string SectionName { get; } = $"{IndexDefinitionOptions.SectionPath(IndexSlug)}:Rule";

    /// <summary><c>MinimumMarketplaces</c>: the least <c>reference_price_daily.marketplace_count</c> on the as-of date.</summary>
    [Range(1, 255)]
    public int MinimumMarketplaces { get; set; } = 3;

    /// <summary><c>MinimumHistoryDays</c>: the number of days up to and including the as-of date that must each have a close.</summary>
    [Range(1, 366)]
    public int MinimumHistoryDays { get; set; } = 14;
}
