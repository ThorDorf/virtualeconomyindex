using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.ColourWalls;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Games.CurrencyLadder;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.QueryParameters;
using VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>Everything the two list page models use, so their constructors stay short.</summary>
public sealed record ItemListPageServices(
    IItemListQuery Query,
    IOtherRankQuery OtherRanks,
    IEnumerable<IItemListFilterDefinition> Filters,
    IPageIndexStateResolver IndexStates,
    IPagePatternBuilder Patterns,
    LeagueNames Leagues,
    ComparedCurrencyReader ComparedCurrencies,
    ICanonicalPathBuilder CanonicalPaths,
    IItemListNodeBuilder StructuredData,
    ItemListFilterBarBuilder FilterBars,
    ItemListNeighbours Neighbours,
    IDisplayFormatter Formatter,
    IItemPictureColour PictureColour,
    ColourWallReader ColourWalls,
    TradingCardFactory TradingCards,
    IStringLocalizer<ItemListText> Text,
    IOptions<ItemListOptions> Options,
    IOptions<ItemPageOptions> ItemPageOptions);
