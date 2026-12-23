using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Updates.List;

/// <summary>The section <c>Pages:Updates</c>.</summary>
public sealed class UpdatesListOptions
{
    public const string SectionName = "Pages:Updates";

    /// <summary>The most updates and the most upcoming events the list shows. The query returns at most 50.</summary>
    [Range(1, 50)]
    public int MaximumEntries { get; set; } = 24;

    /// <summary>The most updates another page shows as its latest ones.</summary>
    [Range(1, 12)]
    public int MaximumLatestEntries { get; set; } = 3;
}
