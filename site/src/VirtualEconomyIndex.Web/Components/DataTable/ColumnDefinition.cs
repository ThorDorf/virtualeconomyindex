namespace VirtualEconomyIndex.Web.Components.DataTable;

/// <summary>One column of a <see cref="DataTableViewComponent"/> (design document section 4.3).</summary>
/// <param name="Key">The name of the column; the cells of a row are looked up by it. The sort parameter carries it.</param>
/// <param name="Header">The visible, already localised heading.</param>
/// <param name="Numeric">True for a column of numbers: right-aligned.</param>
/// <param name="Sortable">True when the heading is a link that sorts the table.</param>
/// <param name="Priority">1 is always shown; 2 is hidden below 48 rem; 3 is hidden below 64 rem.</param>
/// <param name="Width">An optional CSS width such as <c>40px</c> (an image column) or <c>12rem</c>.</param>
public sealed record ColumnDefinition(
    string Key,
    string Header,
    bool Numeric = false,
    bool Sortable = false,
    int Priority = 1,
    string? Width = null);
