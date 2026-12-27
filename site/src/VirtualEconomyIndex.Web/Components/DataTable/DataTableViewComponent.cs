using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Pagination;
using VirtualEconomyIndex.Web.Components.TagHelpers;

namespace VirtualEconomyIndex.Web.Components.DataTable;

/// <summary>
/// The one table component (design document section 4.3): sortable by links, filterable by a GET form, responsive by
/// column priority. No script. The component never sorts, filters or pages the rows: the page model does.
/// </summary>
public sealed class DataTableViewComponent : ViewComponent
{
    private const string CaptionCounterKey = "VirtualEconomyIndex.Web.Components.DataTable.CaptionCounter";

    private readonly IStringLocalizer<DataTableViewComponent> localizer;

    public DataTableViewComponent(IStringLocalizer<DataTableViewComponent> localizer)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
    }

    /// <summary>Builds the table.</summary>
    /// <param name="caption">The caption, also the accessible name of the scroll region. Required.</param>
    /// <param name="columns">The columns, in display order. Required; the first column's cells are row headers.</param>
    /// <param name="rows">The rows, in display order. Required; none shows the empty state.</param>
    /// <param name="sort">The active sort, or null.</param>
    /// <param name="density">The row height.</param>
    /// <param name="stickyFirstColumn">Keeps the first column visible when every column is shown and the table scrolls.</param>
    /// <param name="filter">The name of a partial with the filter fields, rendered inside the GET form; null for no form.</param>
    /// <param name="pagination">The paging position, or null for no pagination.</param>
    /// <param name="showAllColumns">True when the visitor asked for every column (<c>?columns=all</c>).</param>
    /// <param name="footer">A totals row printed in <c>&lt;tfoot&gt;</c>, or null (binding addition).</param>
    /// <param name="captionHidden">Hides the caption visually; it stays the accessible name (binding addition).</param>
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
            ArgumentNullException.ThrowIfNull(column);
            if (column.Priority is < 1 or > 3)
            {
                throw new ArgumentOutOfRangeException(nameof(columns), column.Priority, $"The priority of column '{column.Key}' must be 1, 2 or 3.");
            }
        }

        var request = HttpContext.Request;
        var path = request.PathBase.Add(request.Path).Value ?? "/";
        var query = request.QueryString;

        var columnModels = columns.Select(column => BuildColumn(column, sort, path, query)).ToArray();

        var tableClasses = new List<string> { "data-table" };
        if (density == TableDensity.Compact)
        {
            tableClasses.Add("data-table--compact");
        }

        if (showAllColumns)
        {
            tableClasses.Add("data-table--all-columns");
            if (stickyFirstColumn)
            {
                tableClasses.Add("data-table--sticky-first-column");
            }
        }

        var hasHiddenColumns = columns.Any(column => column.Priority > 1);

        var captionIdentifier = NextCaptionIdentifier();
        var model = new DataTableViewModel(
            Caption: caption,
            CaptionIdentifier: captionIdentifier,
            CaptionHidden: captionHidden,
            TableClass: string.Join(' ', tableClasses),
            Columns: columnModels,
            Rows: rows,
            Footer: footer,
            Filter: string.IsNullOrWhiteSpace(filter) ? null : filter,
            BareUrl: DataTableUrlBuilder.BareUrl(path, query),
            AllColumnsUrl: hasHiddenColumns && !showAllColumns ? DataTableUrlBuilder.AllColumnsUrl(path, query, captionIdentifier) : null,
            Pagination: pagination,
            ApplyFiltersText: localizer["ApplyFilters"].Value,
            ClearFiltersText: localizer["ClearFilters"].Value,
            ShowAllColumnsText: localizer["ShowAllColumns"].Value,
            EmptyTitle: localizer["EmptyTitle"].Value,
            EmptyText: localizer["EmptyText"].Value);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/DataTable/Default.cshtml", model);
    }

    private static DataTableColumnModel BuildColumn(ColumnDefinition column, SortState? sort, string path, Microsoft.AspNetCore.Http.QueryString query)
    {
        var classes = new List<string>();
        if (column.Numeric)
        {
            classes.Add("data-table__numeric");
        }

        if (column.Priority > 1)
        {
            classes.Add("data-table__priority-" + column.Priority.ToString(CultureInfo.InvariantCulture));
        }

        string? sortUrl = null;
        string? ariaSort = null;
        string? icon = null;
        if (column.Sortable)
        {
            sortUrl = DataTableUrlBuilder.SortUrl(path, query, column.Key, sort, column.DescendingFirst);
            var isActive = sort is not null && string.Equals(sort.Key, column.Key, StringComparison.Ordinal);
            ariaSort = isActive ? DataTableUrlBuilder.DirectionValue(sort!.Direction) : "none";
            icon = isActive ? (sort!.Direction == SortDirection.Descending ? IconNames.ArrowDown : IconNames.ArrowUp) : null;
        }

        var widthStyle = string.IsNullOrWhiteSpace(column.Width) ? null : "--data-table-column-width: " + column.Width;
        return new DataTableColumnModel(column, string.Join(' ', classes), sortUrl, ariaSort, icon, widthStyle);
    }

    private string NextCaptionIdentifier()
    {
        // Several tables can share one page, so each caption gets the next number of this request.
        var items = HttpContext.Items;
        var next = items.TryGetValue(CaptionCounterKey, out var value) && value is int current ? current + 1 : 1;
        items[CaptionCounterKey] = next;
        return "data-table-caption-" + next.ToString(CultureInfo.InvariantCulture);
    }
}
