namespace VirtualEconomyIndex.Web.Components.DataTable;

/// <summary>One body or footer row, ready to print.</summary>
/// <param name="Cells">One cell for each column.</param>
/// <param name="Stale">True for a stale row.</param>
public sealed record DataTableRowModel(IReadOnlyList<DataTableCellModel> Cells, bool Stale);
