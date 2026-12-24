using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Stage;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>Everything the page of a price list prints.</summary>
/// <param name="Stage">The opening of the page: one item, its price and its line.</param>
/// <param name="Tiles">The headline figures.</param>
/// <param name="Chart">The prices of the change window as lines that start at 100, or null when no item has prices for all of it.</param>
/// <param name="Columns">The columns of the table.</param>
/// <param name="Rows">The rows of the table; empty while there are no prices.</param>
public sealed record ItemPriceListView(
    StageContent Stage,
    IReadOnlyList<ItemPriceListTile> Tiles,
    ComparisonChart? Chart,
    IReadOnlyList<ColumnDefinition> Columns,
    IReadOnlyList<DataTableRow> Rows);
