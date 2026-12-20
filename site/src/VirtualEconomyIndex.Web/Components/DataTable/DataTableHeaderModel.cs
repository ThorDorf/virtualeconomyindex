namespace VirtualEconomyIndex.Web.Components.DataTable;

/// <summary>One heading cell of the table, ready to print.</summary>
/// <param name="Label">The heading text.</param>
/// <param name="Numeric">True for a right-aligned column.</param>
/// <param name="Priority">1, 2 or 3.</param>
/// <param name="Width">The CSS width, or null.</param>
/// <param name="SortUrl">The link that sorts by this column, or null when the column is not sortable.</param>
/// <param name="AriaSort"><c>none</c>, <c>ascending</c> or <c>descending</c> for a sortable column; null otherwise.</param>
/// <param name="ActiveIcon">The arrow icon of the sorted column, or null.</param>
public sealed record DataTableHeaderModel(
    string Label,
    bool Numeric,
    int Priority,
    string? Width,
    string? SortUrl,
    string? AriaSort,
    string? ActiveIcon);
