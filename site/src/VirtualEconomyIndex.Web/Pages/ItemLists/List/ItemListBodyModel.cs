using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.Pagination;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Components.TradingCardBinder;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>The model of <c>_ItemListBody.cshtml</c>.</summary>
public sealed record ItemListBodyModel(
    ItemListRequest Request,
    string BarePath,
    string Heading,
    StageContent Stage,
    IReadOnlyList<ChoiceItem> SortChoices,
    IReadOnlyList<ChoiceItem> ViewChoices,
    IReadOnlyList<ItemListItemReadModel> Rows,
    IReadOnlyList<ItemGridEntry> Cards,
    IReadOnlyList<ItemGraphTileContent> GraphTiles,
    IReadOnlyList<TradingCardPocket> Pockets,
    string CardPeriod,
    IReadOnlyList<ColumnDefinition> Columns,
    PaginationModel Pagination,
    string GameName,
    IReadOnlyList<ItemListNeighbour> Neighbours,
    string ParentListPath);
