using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.Pagination;

namespace VirtualEconomyIndex.Web.Components.SearchResults;

/// <summary>The body of the search page: the query as the heading, the types, picture cards, text results and the empty state.</summary>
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
            new SearchResultsSuggestion(localizer["SuggestionMovers"].Value, "/movers/"),
            new SearchResultsSuggestion(localizer["SuggestionIndexes"].Value, "/indexes/"),
            new SearchResultsSuggestion(localizer["SuggestionMarketplaces"].Value, "/marketplaces/"),
        ];
    }

    /// <summary>Renders the results.</summary>
    /// <param name="query">What was searched for; printed encoded. Required.</param>
    /// <param name="groups">The tabs, "All" first. Required; empty prints no tabs.</param>
    /// <param name="rows">The results of this page. Required; none prints the empty state.</param>
    /// <param name="currentType">The <see cref="SearchResultGroup.Type"/> being shown; null is the first tab.</param>
    /// <param name="pagination">The paging position, or null.</param>
    public IViewComponentResult Invoke(
        string query,
        IReadOnlyList<SearchResultGroup> groups,
        IReadOnlyList<SearchResultRow> rows,
        string? currentType = null,
        PaginationModel? pagination = null)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(rows);

        // A null value given through the tag helper arrives as an empty string.
        var current = !string.IsNullOrEmpty(currentType) ? currentType : groups.Count == 0 ? null : groups[0].Type;
        var tabs = groups
            .Select(group => new ChoiceItem(
                localizer["TabText", group.Label, formatter.FormatCount(group.Count, CountContext.Table)].Value,
                group.Url,
                string.Equals(group.Type, current, StringComparison.Ordinal)))
            .ToList();

        var model = new SearchResultsViewModel(
            Title: localizer["Title", query].Value,
            TabsLabel: localizer["TabsLabel"].Value,
            Tabs: tabs,
            ResultsHeading: localizer["Caption"].Value,
            CardPeriod: localizer["CardPeriod"].Value,
            Cards: rows
                .Where(HasCard)
                .Select(row => new ItemGridEntry(row.Name, row.Url, row.ImageKey, row.Price, row.ChangePercent))
                .ToList(),
            Rows: rows.Where(row => !HasCard(row)).ToList(),
            RowsFirst: rows.Count > 0 && !HasCard(rows[0]),
            Pagination: pagination,
            EmptyTitle: localizer["EmptyTitle", query].Value,
            EmptyText: localizer["EmptyText"].Value,
            Suggestions: Suggestions(localizer));

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/SearchResults/Default.cshtml", model);
    }

    private static bool HasCard(SearchResultRow row) => row.Price is not null || !string.IsNullOrEmpty(row.ImageKey);
}
