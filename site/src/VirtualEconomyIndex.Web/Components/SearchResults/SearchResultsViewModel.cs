using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.Pagination;

namespace VirtualEconomyIndex.Web.Components.SearchResults;

/// <summary>
/// The data the search results view prints: <paramref name="Cards"/> for results with a picture or a price,
/// <paramref name="Rows"/> for the others, such as articles.
/// <paramref name="RowsFirst"/> is true when the best match is one of the others.
/// </summary>
public sealed record SearchResultsViewModel(
    string Title,
    string TabsLabel,
    IReadOnlyList<ChoiceItem> Tabs,
    string ResultsHeading,
    string CardPeriod,
    IReadOnlyList<ItemGridEntry> Cards,
    IReadOnlyList<SearchResultRow> Rows,
    bool RowsFirst,
    PaginationModel? Pagination,
    string EmptyTitle,
    string EmptyText,
    IReadOnlyList<SearchResultsSuggestion> Suggestions);
