using VirtualEconomyIndex.Web.Components.Pagination;

namespace VirtualEconomyIndex.Web.Components.DataTable;

/// <summary>The values the DataTable markup is written from; every value is resolved by <see cref="DataTableViewComponent"/>.</summary>
/// <param name="CaptionIdentifier">The identifier of the caption; the scroll region is named by it.</param>
/// <param name="Caption">The caption text.</param>
/// <param name="CaptionHidden">True when the caption is visually hidden.</param>
/// <param name="Density">Regular or compact.</param>
/// <param name="StickyFirstColumn">True when the first column sticks while the table scrolls sideways.</param>
/// <param name="ShowAllColumns">True when every column is shown on every width.</param>
/// <param name="FilterPartial">The name of the partial view that prints the filter fields, or null.</param>
/// <param name="ApplyFiltersLabel">The text of the filter submit button.</param>
/// <param name="ClearLabel">The text of the link that removes the filters.</param>
/// <param name="ClearUrl">The bare URL.</param>
/// <param name="Headers">One heading for each column.</param>
/// <param name="Rows">The body rows; empty prints the empty state.</param>
/// <param name="Footer">The footer row, or null.</param>
/// <param name="EmptyTitle">The title of the empty state.</param>
/// <param name="EmptyText">The text of the empty state.</param>
/// <param name="EmptyActionText">The action of the empty state (clear the filters), or null.</param>
/// <param name="ColumnsLabel">The text of the link under the table, or null when every column has priority 1.</param>
/// <param name="ColumnsUrl">The target of that link.</param>
/// <param name="Pagination">The pages below the table, or null.</param>
public sealed record DataTableViewModel(
    string CaptionIdentifier,
    string Caption,
    bool CaptionHidden,
    TableDensity Density,
    bool StickyFirstColumn,
    bool ShowAllColumns,
    string? FilterPartial,
    string ApplyFiltersLabel,
    string ClearLabel,
    string ClearUrl,
    IReadOnlyList<DataTableHeaderModel> Headers,
    IReadOnlyList<DataTableRowModel> Rows,
    DataTableRowModel? Footer,
    string EmptyTitle,
    string EmptyText,
    string? EmptyActionText,
    string? ColumnsLabel,
    string? ColumnsUrl,
    PaginationModel? Pagination);
