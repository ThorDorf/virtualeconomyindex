using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.Cs2ListedMarketCapitalisation;

/// <summary>The section <c>Indexes:Definitions:cs2-market-capitalisation:Rule</c> (task ING-039).</summary>
public sealed class Cs2ListedMarketCapitalisationOptions
{
    /// <summary>The slug of the index this provider serves (product specification section 3.14).</summary>
    public const string IndexSlug = "cs2-market-capitalisation";

    /// <summary>The configuration path of the section.</summary>
    public static string SectionName { get; } = $"{IndexDefinitionOptions.SectionPath(IndexSlug)}:Rule";

    /// <summary><c>MaximumAgeHours</c>: an hourly snapshot older than this gives no value.</summary>
    [Range(1, 48)]
    public int MaximumAgeHours { get; set; } = 2;
}
