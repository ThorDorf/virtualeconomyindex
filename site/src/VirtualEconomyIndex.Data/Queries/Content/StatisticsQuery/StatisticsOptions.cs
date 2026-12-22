using System.ComponentModel.DataAnnotations;

#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>The rules of the statistics figures, configuration section <c>Data:Statistics</c>.</summary>
public sealed class StatisticsOptions
{
    public const string SectionName = "Data:Statistics";

    /// <summary>A price counts only when at least this many marketplaces ask for the item, so one seller's wish price never sets a record.</summary>
    [Range(1, 20)]
    public int MinimumMarketplaceCount { get; set; } = 2;

    /// <summary>The most marketplaces named together when they share the lowest or highest fee; more are not named.</summary>
    [Range(1, 10)]
    public int MaximumNamedMarketplaces { get; set; } = 3;
}
