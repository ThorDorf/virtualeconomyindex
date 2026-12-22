using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Search.Results;

/// <summary>Limits of the search page, bound from <c>Pages:Search</c>.</summary>
public sealed class SearchPageOptions
{
    public const string SectionName = "Pages:Search";

    /// <summary>Results read for one search; the search query returns at most 50.</summary>
    [Range(1, 50)]
    public int MaximumResults { get; set; } = 50;

    [Range(1, 50)]
    public int PageSize { get; set; } = 20;
}
