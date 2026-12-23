using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Items.PlayerExchange;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceHistory;

/// <summary>
/// The item page and the variant page: how easily the shown variant sells, in the three numbers that say it (how many are
/// for sale, what buyers offer, the liquidity score). A number that is not known is left out, and a game whose one price source
/// is not a shop has none of them.
/// </summary>
public sealed class StatisticsSection(
    IVariantPageQuery variantPageQuery,
    IDisplayFormatter formatter,
    IStringLocalizer<StatisticsSection> text,
    IOptions<ItemPriceHistoryOptions> options,
    IOptions<ItemPageOptions> itemPageOptions,
    IOptions<PlayerExchangeOptions> playerExchangeOptions) : IPageSection<ItemPageContext>
{
    private const int HighAndLowPeriodDays = 30;

    /// <summary>A lone number under a heading of its own looks as if something is missing.</summary>
    private const int MinimumTiles = 2;

    /// <summary>Right under the prices by marketplace: they say how many of those offers there are and how fast they sell.</summary>
    public int Order => 551;

    public string PartialPath => "~/Pages/Items/PriceHistory/_Statistics.cshtml";

    public async ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var variant = context.SelectedVariant;
        if (variant is null || itemPageOptions.Value.GamesWithOnePriceSource.Contains(context.Item.Game.Slug, StringComparer.Ordinal))
        {
            return null;
        }

        var item = context.Item;
        var page = await variantPageQuery.GetAsync(item.Game.Slug, item.Item.Slug, variant.Slug, cancellationToken);

        // How far the price went says the most where nothing tells how easily an item sells: in a game with its own currency.
        var period = formatter.PricesAreConvertible ? null : page?.Statistics.FirstOrDefault(candidate => candidate.Days == HighAndLowPeriodDays && candidate.HasFullPeriod);

        // The highest buy order of the current rows; a stale row counts toward no metric (product specification section 2.3).
        // A game with several markets has them in the table by market; across places in the game they make no spread.
        var hasTableByMarket = !formatter.PricesAreConvertible && page?.Marketplaces.Count > 1;
        var highestBid = hasTableByMarket ? null : page?.Marketplaces
            .Where(row => row.Freshness == PriceFreshness.Current)
            .Max(row => row.HighestBuyOrderPrice?.Amount);

        // What a player gets for the item says this better.
        if (highestBid is not null && playerExchangeOptions.Value.Games.ContainsKey(item.Game.Slug))
        {
            return null;
        }

        // The score compares marketplaces, so it says nothing about the one exchange inside a game.
        var score = formatter.PricesAreConvertible ? page?.LiquidityScore : null;
        var paths = options.Value;

        var tiles = new List<StatisticModel>
        {
            // The exchange inside a game does not tell how many are for sale.
            Count("Listings", formatter.PricesAreConvertible ? variant.TotalQuantity : 0, paths.VolumeAndListingsMethodologyPath),
            Tile("HighestBid", Price(highestBid), paths.HighestBidMethodologyPath),
            Tile("HighThirtyDays", Price(period?.High), paths.ReferencePriceMethodologyPath),
            Tile("LowThirtyDays", Price(period?.Low), paths.ReferencePriceMethodologyPath),
            Tile(
                "LiquidityScore",
                score is { } value ? formatter.FormatCount(value, CountContext.Tile) : string.Empty,
                paths.LiquidityScoreMethodologyPath,
                score is { } labelled ? text["Liquidity" + LiquidityScoreCalculator.GetLabel(labelled)].Value : null),
        };

        // Without a price there is nothing to tell.
        var known = tiles.Where(tile => tile.Value.Length > 0).ToList();
        return variant.LowestPrice is null || known.Count < MinimumTiles
            ? null
            : new StatisticsModel(text[formatter.PricesAreConvertible ? "Heading" : "HeadingInGameCurrency"].Value, known);
    }

    private string Price(decimal? amount) => amount is null ? string.Empty : formatter.FormatPrice(amount);

    private StatisticModel Tile(string key, string value, string methodologyPath, string? note = null) =>
        new(text[key].Value, value, null, methodologyPath, note);

    private StatisticModel Count(string key, int count, string methodologyPath)
    {
        var shown = formatter.FormatCount(count, CountContext.Tile);
        var full = formatter.FormatCount(count, CountContext.Table);
        return new(text[key].Value, count == 0 ? string.Empty : shown, shown == full ? null : full, methodologyPath, null);
    }
}
