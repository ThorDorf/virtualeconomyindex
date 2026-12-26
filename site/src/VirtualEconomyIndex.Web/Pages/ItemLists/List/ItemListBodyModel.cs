using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.ColourWall;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.Pagination;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Components.TradingCardBinder;
using VirtualEconomyIndex.Web.Pages.Games.CurrencyExchange;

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
    string ParentListPath,
    ColourWallContent? ColourWall)
{
    public string GameSlug { get; init; } = string.Empty;

    public string CategoryPath { get; init; } = string.Empty;

    /// <summary>The address an item of the list leads to.</summary>
    public required Func<ItemListItemReadModel, string> ItemPathOf { get; init; }

    /// <summary>The price of an item in the second currency of its game; null when there is none.</summary>
    public Func<ItemListItemReadModel, string?> SecondPriceOf { get; init; } = _ => null;

    /// <summary>Opens the page in place of the stage when the list is one of currencies.</summary>
    public CurrencyExchangeModel? Exchange { get; init; }

    /// <summary>The filters above the list.</summary>
    public required ItemListFilterBar FilterBar { get; init; }

    /// <summary>The name of the list when it shows all its items from the first on, or null for a filtered list and a later page.</summary>
    public string? SetName { get; init; }
}
