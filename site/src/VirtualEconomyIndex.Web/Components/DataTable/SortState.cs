namespace VirtualEconomyIndex.Web.Components.DataTable;

/// <summary>The column a table is sorted by and the direction.</summary>
/// <param name="Key">The <see cref="ColumnDefinition.Key"/> of the sorted column.</param>
/// <param name="Direction">The sort direction.</param>
public sealed record SortState(string Key, SortDirection Direction);
