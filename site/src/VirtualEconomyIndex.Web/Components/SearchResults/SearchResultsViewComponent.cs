using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Pagination;
using VirtualEconomyIndex.Web.Components.Tabs;

namespace VirtualEconomyIndex.Web.Components.SearchResults;

/// <summary>The body of the search page: the query as the heading, type tabs, the result table and the empty state.</summary>
public sealed class SearchResultsViewComponent : ViewComponent
{
    private readonly IStringLocalizer<SearchResultsViewComponent> localizer;
    private readonly IDisplayFormatter formatter;

    public SearchResultsViewComponent(IStringLocalizer<SearchResultsViewComponent> localizer, IDisplayFormatter formatter)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        this.formatter = formatter ?? throw new ArgumentNullException(nameof(formatter));
    }

    /// <summary>The three places to go when there is nothing to show; the search page lists them before a search too.</summary>
    public static IReadOnlyList<SearchResultsSuggestion> Suggestions(IStringLocalizer<SearchResultsViewComponent> localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        return
        [
            new SearchResultsSuggestion(localizer["SuggestionGame"].Value, "/cs2/"),
            new SearchResultsSuggestion(localizer["SuggestionAllItems"].Value, "/cs2/all-items/"),
            new SearchResultsSuggestion(localizer["SuggestionCases"].Value, "/cs2/cases/"),
        ];
    }

    /// <summary>Renders the results.</summary>
    /// <param name="query">What was searched for; printed encoded. Required.</param>
    /// <param name="groups">The tabs, "All" first. Required; empty prints no tabs.</param>
    /// <param name="rows">The results of this page. Required; none prints the empty state.</param>
    /// <param name="currentType">The <see cref="SearchResultGroup.Type"/> being shown; null is the first tab.</param>
    /// <param name="pagination">The paging position, or null.</param>
    /// <param name="showAllColumns">True for <c>?columns=all</c>, the link the table offers on narrow screens.</param>
    public IViewComponentResult Invoke(
        string query,
        IReadOnlyList<SearchResultGroup> groups,
        IReadOnlyList<SearchResultRow> rows,
        string? currentType = null,
        PaginationModel? pagination = null,
        bool showAllColumns = false)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(rows);

        // A null value given through the tag helper arrives as an empty string.
        var current = !string.IsNullOrEmpty(currentType) ? currentType : groups.Count == 0 ? null : groups[0].Type;
        var tabs = groups
            .Select(group => new TabItem(
                localizer["TabText", group.Label, formatter.FormatCount(group.Count, CountContext.Table)].Value,
                group.Url,
                string.Equals(group.Type, current, StringComparison.Ordinal)))
            .ToList();

        var model = new SearchResultsViewModel(
            Title: localizer["Title", query].Value,
            TabsLabel: localizer["TabsLabel"].Value,
            Tabs: tabs,
            Caption: localizer["Caption"].Value,
            PriceSource: localizer["PriceSource"].Value,
            Columns:
            [
                new ColumnDefinition("name", localizer["ColumnName"].Value),
                new ColumnDefinition("type", localizer["ColumnType"].Value, Priority: 2),
                new ColumnDefinition("price", localizer["ColumnPrice"].Value, Numeric: true),
                new ColumnDefinition("change", localizer["ColumnSevenDays"].Value, Numeric: true, Priority: 2),
            ],
            Rows: rows,
            Pagination: pagination,
            ShowAllColumns: showAllColumns,
            EmptyTitle: localizer["EmptyTitle", query].Value,
            EmptyText: localizer["EmptyText"].Value,
            Suggestions: Suggestions(localizer));

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/SearchResults/Default.cshtml", model);
    }
}
