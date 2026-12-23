namespace VirtualEconomyIndex.Web.Components.DataTable;

/// <summary>One column of a <see cref="DataTableViewComponent"/> table (design document section 4.3).</summary>
/// <param name="Key">The key of the column: the key of its cell in <see cref="DataTableRow.Cells"/> and its <c>sort</c> value.</param>
/// <param name="Header">The localised header text.</param>
/// <param name="Numeric">True for right-aligned number columns.</param>
/// <param name="Sortable">True when the header is a sort link.</param>
/// <param name="Priority">1 is always shown; 2 is hidden below 48 rem; 3 is hidden below 64 rem, unless every column is shown.</param>
/// <param name="DescendingFirst">True when the first click on the header puts the largest value on top.</param>
/// <param name="Width">An optional CSS width such as <c>40%</c> or <c>12rem</c>.</param>
public sealed record ColumnDefinition(
    string Key,
    string Header,
    bool Numeric = false,
    bool Sortable = false,
    int Priority = 1,
    string? Width = null,
    bool DescendingFirst = false);
