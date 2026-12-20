namespace VirtualEconomyIndex.Web.Components.DataTable;

/// <summary>The column a table is sorted by, as the page model read it from the query string.</summary>
/// <param name="Key">The <see cref="ColumnDefinition.Key"/> of the sorted column.</param>
/// <param name="Direction">The direction of the sort.</param>
public sealed record SortState(string Key, SortDirection Direction);
