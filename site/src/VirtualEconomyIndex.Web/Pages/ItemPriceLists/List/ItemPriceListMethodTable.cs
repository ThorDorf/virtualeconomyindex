using VirtualEconomyIndex.Web.Components.DataTable;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>A table of what the highest level costs.</summary>
public sealed record ItemPriceListMethodTable(string Heading, string Introduction, IReadOnlyList<ColumnDefinition> Columns, IReadOnlyList<DataTableRow> Rows);
