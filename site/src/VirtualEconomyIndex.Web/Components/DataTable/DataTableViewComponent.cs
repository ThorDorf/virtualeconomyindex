using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Pagination;
using VirtualEconomyIndex.Web.Components.TagHelpers;

namespace VirtualEconomyIndex.Web.Components.DataTable;

/// <summary>
/// The one table of the site (design document section 4.3): sortable by links, filterable by a GET form, responsive by
/// column priority, with no script. The component sorts, filters and pages nothing; the page model passes rows that are
/// already in order. Links are built from the current request path and query string by <see cref="DataTableUrlBuilder"/>.
/// </summary>
public sealed class DataTableViewComponent : ViewComponent
{
    private const string CaptionIdentifierPrefix = "data-table-caption-";
    private const string TableCountItemKey = "VirtualEconomyIndex.Web.Components.DataTable.Count";
    private const int LowestPriority = 1;
    private const int HighestPriority = 3;

    private readonly IStringLocalizer<DataTableViewComponent> localizer;
    private readonly IDisplayFormatter formatter;

    public DataTableViewComponent(IStringLocalizer<DataTableViewComponent> localizer, IDisplayFormatter formatter)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        this.formatter = formatter ?? throw new ArgumentNullException(nameof(formatter));
    }

    /// <summary>Renders the table.</summary>
    /// <param name="caption">The caption. Required.</param>
    /// <param name="columns">The columns. Required; the first one is the row header.</param>
    /// <param name="rows">The rows, in display order. Required; none prints the empty state.</param>
    /// <param name="sort">The current sort, or null.</param>
    /// <param name="density">Regular (40 pixel rows) or compact (36 pixel rows).</param>
    /// <param name="stickyFirstColumn">Whether the first column sticks when every column is shown and the table scrolls sideways.</param>
    /// <param name="filter">The name of a partial view that prints the filter fields inside the GET form, or null.</param>
    /// <param name="pagination">The pages below the table, or null.</param>
    /// <param name="showAllColumns">True to show every column on every width.</param>
    /// <param name="footer">A footer row, printed in <c>tfoot</c>, or null.</param>
    /// <param name="captionHidden">True to hide the caption visually; it stays for assistive technology.</param>
    public IViewComponentResult Invoke(
        string caption,
        IReadOnlyList<ColumnDefinition> columns,
        IReadOnlyList<DataTableRow> rows,
        SortState? sort = null,
        TableDensity density = TableDensity.Regular,
        bool stickyFirstColumn = true,
        string? filter = null,
        PaginationModel? pagination = null,
        bool showAllColumns = false,
        DataTableRow? footer = null,
        bool captionHidden = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(caption);
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(rows);
        if (columns.Count == 0)
        {
            throw new ArgumentException("A table needs at least one column.", nameof(columns));
        }

        foreach (var column in columns)
        {
            if (column.Priority is < LowestPriority or > HighestPriority)
            {
                throw new ArgumentOutOfRangeException(nameof(columns), column.Priority, $"The priority of column \"{column.Key}\" must be 1, 2 or 3.");
            }
        }

        var path = Request.Path.HasValue ? Request.Path.Value! : "/";
        var query = Request.QueryString.Value;
        var hasHiddenColumns = columns.Any(column => column.Priority > LowestPriority);

        var headers = columns.Select(column => BuildHeader(column, sort, path, query)).ToList();
        var bodyRows = rows.Select(row => BuildRow(row, columns)).ToList();
        var footerRow = footer is null ? null : BuildRow(footer, columns);

        var clearUrl = DataTableUrlBuilder.BuildBareUrl(path);
        string? columnsLabel = null;
        string? columnsUrl = null;
        if (hasHiddenColumns)
        {
            columnsLabel = localizer[showAllColumns ? "ShowFewerColumnsLabel" : "ShowAllColumnsLabel"].Value;
            columnsUrl = showAllColumns
                ? DataTableUrlBuilder.BuildFewerColumnsUrl(path, query)
                : DataTableUrlBuilder.BuildAllColumnsUrl(path, query);
        }

        var model = new DataTableViewModel(
            NextCaptionIdentifier(),
            caption,
            captionHidden,
            density,
            stickyFirstColumn,
            showAllColumns,
            string.IsNullOrWhiteSpace(filter) ? null : filter,
            localizer["ApplyFiltersLabel"].Value,
            localizer["ClearLabel"].Value,
            clearUrl,
            headers,
            bodyRows,
            footerRow,
            localizer["EmptyTitle"].Value,
            localizer["EmptyText"].Value,
            string.IsNullOrWhiteSpace(filter) ? null : localizer["ClearFiltersLabel"].Value,
            columnsLabel,
            columnsUrl,
            pagination);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/DataTable/Default.cshtml", model);
    }

    private static DataTableHeaderModel BuildHeader(ColumnDefinition column, SortState? sort, string path, string? query)
    {
        if (!column.Sortable)
        {
            return new DataTableHeaderModel(column.Header, column.Numeric, column.Priority, column.Width, null, null, null);
        }

        var isSorted = sort is not null && string.Equals(sort.Key, column.Key, StringComparison.Ordinal);
        var sortUrl = DataTableUrlBuilder.BuildSortUrl(path, query, column.Key, DataTableUrlBuilder.NextDirection(sort, column.Key));
        var ariaSort = isSorted ? DataTableUrlBuilder.DirectionValue(sort!.Direction) : "none";
        var icon = !isSorted ? null : sort!.Direction == SortDirection.Ascending ? IconNames.ArrowUp : IconNames.ArrowDown;
        return new DataTableHeaderModel(column.Header, column.Numeric, column.Priority, column.Width, sortUrl, ariaSort, icon);
    }

    private DataTableRowModel BuildRow(DataTableRow row, IReadOnlyList<ColumnDefinition> columns)
    {
        ArgumentNullException.ThrowIfNull(row);

        var cells = columns
            .Select((column, index) => new DataTableCellModel(
                row.Cells.TryGetValue(column.Key, out var content) ? content : formatter.MissingValueHtml(),
                column.Numeric,
                column.Priority,
                index == 0))
            .ToList();
        return new DataTableRowModel(cells, row.Stale);
    }

    /// <summary>A caption identifier that is unique on the page: the first table is 1, the next 2.</summary>
    private string NextCaptionIdentifier()
    {
        var count = HttpContext.Items.TryGetValue(TableCountItemKey, out var existing) && existing is int number ? number + 1 : 1;
        HttpContext.Items[TableCountItemKey] = count;
        return CaptionIdentifierPrefix + count.ToString(CultureInfo.InvariantCulture);
    }
}
