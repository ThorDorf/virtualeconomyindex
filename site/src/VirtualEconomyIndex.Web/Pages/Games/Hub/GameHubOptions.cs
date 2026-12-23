using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>The <c>GameHub</c> configuration section (task WEB-017). Every key has a default here.</summary>
public sealed class GameHubOptions
{
    public const string SectionName = "GameHub";

    /// <summary>The hub shows this many categories as cards and names the others in one list below them.</summary>
    [Range(1, 200)]
    public int CategoryCardCount { get; set; } = 24;

    /// <summary>The number of drawn cards under "Up most this week".</summary>
    [Range(1, 24)]
    public int RisingCardCount { get; set; } = 5;

    /// <summary>The number of cards in the small fan of a category, in games whose cards are drawn.</summary>
    [Range(1, 5)]
    public int CategoryFanCardCount { get; set; } = 3;

    /// <summary>The games that have cases and collections, whose hubs link to those two lists.</summary>
    [Required]
    public IReadOnlyList<string> GamesWithCases { get; set; } = ["cs2"];

    /// <summary>
    /// The index whose value is a market value in dollars, not points. The hub shows it as the market capitalisation
    /// tile, so it gets no index tile and is never the index of the chart.
    /// </summary>
    [Required]
    public string MarketCapitalisationIndexSlug { get; set; } = "cs2-market-capitalisation";

    /// <summary>"Market today" needs at least this many numbers; one alone in a wide row says little.</summary>
    [Range(1, 10)]
    public int MarketTileMinimumCount { get; set; } = 3;

    /// <summary>The number of items under "Up most this week" on the hub of a game without an index.</summary>
    [Range(1, 24)]
    public int RisingItemCount { get; set; } = 9;

    /// <summary>The lowest price of those items in the currency of the game, by game slug, so that a move of one coin is not the news of the week. 1 for a game not named.</summary>
    public Dictionary<string, int> RisingItemMinimumPrices { get; } = new(StringComparer.Ordinal) { ["osrs"] = 1000, ["albion"] = 1000, ["rs3"] = 1000, ["pokemon"] = 10, ["yu-gi-oh"] = 10 };

    /// <summary>The games whose items come from the calculated list of gainers, because their offers for rarely traded items jump without any news in it.</summary>
    public IReadOnlyList<string> RisingItemsFromMovers { get; set; } = ["ffxiv", "eve", "albion"];

    /// <summary>
    /// The games whose source names a price but not how many are for sale. Their items cannot be ranked by the money listed for them,
    /// so the hub has no market map and no budget row.
    /// </summary>
    public IReadOnlyList<string> GamesWithoutListedQuantity { get; set; } = ["albion"];

    /// <summary>
    /// The games whose category cards name the dearest item of the category, with the days with trades that item needs in the
    /// last 30 (<see cref="VirtualEconomyIndex.Data.Queries.Catalogue.ICategoryShowpieceQuery"/>).
    /// </summary>
    public Dictionary<string, int> ShowpieceMinimumTradedDays { get; } = new(StringComparer.Ordinal);

    /// <summary>The number of these cards; the other categories are folded away.</summary>
    [Range(1, 100)]
    public int ShowpieceCategoryCount { get; set; } = 12;

    /// <summary>A larger rise in a week comes from a single odd sale of a thinly traded item, not from the market, so it is not shown among them.</summary>
    [Range(1, 10000)]
    public decimal RisingItemMaximumChangePercent { get; set; } = 60;

    /// <summary>The number of items read beyond the shown ones, to replace those with a larger rise.</summary>
    [Range(0, 100)]
    public int RisingItemSpareCount { get; set; } = 20;

    /// <summary>The methodology page of the market capitalisation tile.</summary>
    [Required]
    public string MarketCapitalisationMethodologyPath { get; set; } = "/methodology/market-capitalisation/";

    /// <summary>The page that names the source of every price.</summary>
    [Required]
    public string SourceMethodologyPath { get; set; } = "/methodology/data-sources/";

    /// <summary>The methodology page of the index tiles, and of the chart when the index has no page of its own.</summary>
    [Required]
    public string IndexMethodologyPath { get; set; } = "/methodology/index-rules/";

    /// <summary>The number of items read for the market map, the category pictures and the budget row.</summary>
    [Range(1, 1000)]
    public int MarketItemReadCount { get; set; } = 200;

    /// <summary>The number of tiles of the market map; 5 large, 6 wide and 16 small ones fill its grid.</summary>
    [Range(1, 60)]
    public int MarketMapItemCount { get; set; } = 27;

    /// <summary>With fewer items than this the hub has no market map.</summary>
    [Range(1, 60)]
    public int MarketMapMinimumItemCount { get; set; } = 11;

    /// <summary>The small tiles below the large ones stand in rows of this many; an unfinished last row is left out.</summary>
    [Range(1, 24)]
    public int MarketMapSmallTilesPerRow { get; set; } = 8;

    /// <summary>From this change on, up or down, a tile has the middle colour.</summary>
    [Range(0.1, 100)]
    public decimal MarketMapMediumChangePercent { get; set; } = 5m;

    /// <summary>From this change on, up or down, a tile has the strongest colour.</summary>
    [Range(0.1, 1000)]
    public decimal MarketMapLargeChangePercent { get; set; } = 15m;

    /// <summary>The number of items of the "What does your budget buy?" row.</summary>
    [Range(2, 60)]
    public int BudgetItemCount { get; set; } = 24;

    /// <summary>The "Surprise me" stage shows the item with this rank by listed value, so not one the page opens with.</summary>
    [Range(1, 200)]
    public int SurprisePictureRank { get; set; } = 8;

    /// <summary>The picture of the "Surprise me" stage by game slug, one of our own drawings, for a game whose items give none.</summary>
    public Dictionary<string, string> SurpriseDrawings { get; } = new(StringComparer.Ordinal)
    {
        ["mtg"] = ItemDrawing.KeyOf("pack", "teal"),
        ["osrs"] = ItemDrawing.KeyOf("potion", "red"),
        ["rs3"] = ItemDrawing.KeyOf("crown", "blue"),
    };

    /// <summary>With fewer items than this the hub has no budget row.</summary>
    [Range(2, 60)]
    public int BudgetMinimumItemCount { get; set; } = 8;

    /// <summary>The slider starts at the item nearest to this price in US dollars.</summary>
    [Range(1, 10000)]
    public decimal BudgetStartPrice { get; set; } = 50m;

    /// <summary>
    /// The quick choices of the budget row in the currency of the game, by game slug; the slider starts at the middle one. In a
    /// game named here items without a picture stand in the row too, and the row climbs in even steps from the cheapest to the
    /// most expensive. For Guild Wars 2 in copper: 1, 100 and 2,000 gold.
    /// </summary>
    public Dictionary<string, IReadOnlyList<decimal>> BudgetQuickPrices { get; } = new(StringComparer.Ordinal) { ["gw2"] = [10_000m, 1_000_000m, 20_000_000m] };

    /// <summary>The number of cards of the risers, the fallers and the newest cases.</summary>
    [Range(1, 10)]
    public int CardCount { get; set; } = 4;

    /// <summary>The items that open the start page of a game, in order: the ones every player knows. Web.GameDecks.json.</summary>
    public Dictionary<string, IReadOnlyList<string>> DeckItemSlugs { get; } = new(StringComparer.Ordinal);

    /// <summary>With fewer items the page opens with one item instead.</summary>
    [Range(1, 24)]
    public int DeckMinimumItemCount { get; set; } = 4;

    [Range(1, 24)]
    public int DeckItemCount { get; set; } = 10;

    /// <summary>A rise or fall below this is no news, so it has no place in the deck.</summary>
    [Range(0, 100)]
    public decimal DeckMoverMinimumChangePercent { get; set; } = 5m;

    /// <summary>A row of rises or falls with fewer items looks broken and is left out.</summary>
    [Range(1, 24)]
    public int MoverMinimumItemCount { get; set; } = 4;

    /// <summary>This many of the most valuable items are read to fill a deck that has too few chosen ones.</summary>
    [Range(1, 200)]
    public int DeckCandidateCount { get; set; } = 40;
}
