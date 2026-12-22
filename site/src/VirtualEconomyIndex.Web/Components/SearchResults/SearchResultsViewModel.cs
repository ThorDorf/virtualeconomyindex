using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Pagination;
using VirtualEconomyIndex.Web.Components.Tabs;

namespace VirtualEconomyIndex.Web.Components.SearchResults;

/// <summary>The data the search results view prints.</summary>
public sealed record SearchResultsViewModel(
    string Title,
    string TabsLabel,
    IReadOnlyList<TabItem> Tabs,
    string Caption,
    string PriceSource,
    IReadOnlyList<ColumnDefinition> Columns,
    IReadOnlyList<SearchResultRow> Rows,
    PaginationModel? Pagination,
    bool ShowAllColumns,
    string EmptyTitle,
    string EmptyText,
    IReadOnlyList<SearchResultsSuggestion> Suggestions);
