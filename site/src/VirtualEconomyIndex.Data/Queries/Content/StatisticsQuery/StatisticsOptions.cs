using System.ComponentModel.DataAnnotations;

#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>The rules of the statistics figures, configuration section <c>Data:Statistics</c>.</summary>
public sealed class StatisticsOptions
{
    public const string SectionName = "Data:Statistics";

    /// <summary>A price counts only when at least this many marketplaces ask for the item, so the wish price of one seller does not set the price.</summary>
    [Range(1, 20)]
    public int MinimumMarketplaceCount { get; set; } = 3;

    /// <summary>The lowest, median and highest fee are given only when at least this many marketplaces charge one fixed fee.</summary>
    [Range(1, 20)]
    public int MinimumFixedFeeCount { get; set; } = 3;

    /// <summary>The most marketplaces named together when they share the lowest or highest fee; more are not named.</summary>
    [Range(1, 10)]
    public int MaximumNamedMarketplaces { get; set; } = 3;
}
