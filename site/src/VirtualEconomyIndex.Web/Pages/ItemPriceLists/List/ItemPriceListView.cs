using VirtualEconomyIndex.Web.Components.DataTable;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>Everything the page of a price list prints.</summary>
/// <param name="Tiles">The headline figures.</param>
/// <param name="Chart">The prices of a year as lines that start at 100, or null when no item has a year of prices.</param>
/// <param name="Columns">The columns of the table.</param>
/// <param name="Rows">The rows of the table; empty while there are no prices.</param>
/// <param name="OtherLists">The links to the other lists of the game.</param>
public sealed record ItemPriceListView(
    IReadOnlyList<ItemPriceListTile> Tiles,
    ComparisonChart? Chart,
    IReadOnlyList<ColumnDefinition> Columns,
    IReadOnlyList<DataTableRow> Rows,
    IReadOnlyList<ItemPriceListLink> OtherLists);
