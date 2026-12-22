using VirtualEconomyIndex.Web.Components.Pagination;
using VirtualEconomyIndex.Web.Components.SearchResults;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Sample data for the search results style guide examples. Fixed values only.</summary>
public static class SearchResultsFixtures
{
    public const string Query = "redline";

    public const string LongQuery = "StatTrak Desert Eagle printstream with a very long name that keeps going on FFFFF";

    public const string MarkupQuery = "<b>x</b>";

    public static IReadOnlyList<SearchResultGroup> Groups { get; } =
    [
        new("all", "All", 42, "/search/?q=redline"),
        new("items", "Items", 40, "/search/?q=redline&type=items"),
        new("articles", "Articles", 2, "/search/?q=redline&type=articles"),
    ];

    public static IReadOnlyList<SearchResultRow> Rows { get; } =
    [
        new("AK-47 | Redline", "/cs2/items/ak-47-redline/", null, "Item", 14.25m, 3.2m),
        new("AWP | Redline", "/cs2/items/awp-redline/", null, "Item", 1234567.89m, -1.4m),
        new("How prices are recorded", "/methodology/reference-price/", null, "Article", null, null),
    ];

    public static PaginationModel Pagination { get; } = new(1, 3, "/search/?q=redline", 20);
}
