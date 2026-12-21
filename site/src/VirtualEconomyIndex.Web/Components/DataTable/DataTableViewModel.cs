using VirtualEconomyIndex.Web.Components.Pagination;

namespace VirtualEconomyIndex.Web.Components.DataTable;

/// <summary>The values the DataTable markup is written from; every value is resolved by <see cref="DataTableViewComponent"/>.</summary>
public sealed record DataTableViewModel(
    string Caption,
    string CaptionIdentifier,
    bool CaptionHidden,
    string TableClass,
    IReadOnlyList<DataTableColumnModel> Columns,
    IReadOnlyList<DataTableRow> Rows,
    DataTableRow? Footer,
    string? Filter,
    string BareUrl,
    string? AllColumnsUrl,
    PaginationModel? Pagination,
    string ApplyFiltersText,
    string ClearFiltersText,
    string ShowAllColumnsText,
    string EmptyTitle,
    string EmptyText);
