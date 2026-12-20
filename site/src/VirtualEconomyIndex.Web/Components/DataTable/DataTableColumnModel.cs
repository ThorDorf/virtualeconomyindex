namespace VirtualEconomyIndex.Web.Components.DataTable;

/// <summary>One header cell as the DataTable view prints it.</summary>
/// <param name="Definition">The column.</param>
/// <param name="CellClass">The classes of every cell of the column, possibly empty.</param>
/// <param name="SortUrl">The sort link, or null when the column is not sortable.</param>
/// <param name="AriaSort">The <c>aria-sort</c> value of a sortable column, or null.</param>
/// <param name="ActiveIcon">The arrow icon name of the active sort column, or null.</param>
/// <param name="WidthStyle">The <c>style</c> attribute passing the column width as a custom property, or null.</param>
public sealed record DataTableColumnModel(
    ColumnDefinition Definition,
    string CellClass,
    string? SortUrl,
    string? AriaSort,
    string? ActiveIcon,
    string? WidthStyle);
