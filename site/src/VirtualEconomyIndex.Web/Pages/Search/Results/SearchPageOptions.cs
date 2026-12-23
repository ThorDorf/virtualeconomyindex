using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Search.Results;

/// <summary>Limits of the search page, bound from <c>Pages:Search</c>.</summary>
public sealed class SearchPageOptions
{
    public const string SectionName = "Pages:Search";

    /// <summary>Results read for one search; the search query returns at most 50.</summary>
    [Range(1, 50)]
    public int MaximumResults { get; set; } = 50;

    /// <summary>Pictures beside the best result. Who wants another one types more.</summary>
    [Range(1, 50)]
    public int MaximumTiles { get; set; } = 24;

    [Range(1, 50)]
    public int MaximumTextLinks { get; set; } = 6;

    /// <summary>With fewer pictures than this, items of the same kind follow.</summary>
    [Range(0, 50)]
    public int NeighboursBelow { get; set; } = 6;

    [Range(1, 50)]
    public int MaximumNeighbours { get; set; } = 12;
}
