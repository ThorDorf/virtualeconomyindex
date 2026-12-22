using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceHistory;

/// <summary>
/// Section 7 of the item page and the variant page (task WEB-021): the statistic tiles of the selected variant. Every tile
/// of product specification section 3.4 is always there; a value no read model holds is the missing-value dash
/// (convention W10).
/// </summary>
public sealed class StatisticsSection(
    IVariantPageQuery variantPageQuery,
    IDisplayFormatter formatter,
    IStringLocalizer<StatisticsSection> text,
    IOptions<ItemPriceHistoryOptions> options) : IPageSection<ItemPageContext>
{
    private const int HighAndLowPeriodDays = 30;

    public int Order => 700;

    public string PartialPath => "~/Pages/Items/PriceHistory/_Statistics.cshtml";

    public async ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var variant = context.SelectedVariant;
        if (variant is null)
        {
            return null;
        }

        var item = context.Item;
        var page = await variantPageQuery.GetAsync(item.Game.Slug, item.Item.Slug, variant.Slug, cancellationToken);
        var period = page?.Statistics.FirstOrDefault(candidate => candidate.Days == HighAndLowPeriodDays);

        // The highest buy order of the current rows; a stale row counts toward no metric (product specification section 2.3).
        // A game with several markets has them in the table by market; across places in the game they make no spread.
        var hasTableByMarket = !formatter.PricesAreConvertible && page?.Marketplaces.Count > 1;
        var highestBid = hasTableByMarket ? null : page?.Marketplaces
            .Where(row => row.Freshness == PriceFreshness.Current)
            .Max(row => row.HighestBuyOrderPrice?.Amount);
        var spread = hasTableByMarket ? null : page?.SpreadPercent;

        // The score compares marketplaces, so it says nothing about the one exchange inside a game.
        var score = formatter.PricesAreConvertible ? page?.LiquidityScore : null;
        var paths = options.Value;

        var tiles = new List<StatisticModel>
        {
            Tile("HighestBid", Price(highestBid), paths.HighestBidMethodologyPath),
            Tile(
                "Spread",
                spread is { } percent ? formatter.FormatSharePercent(percent) : string.Empty,
                paths.SpreadMethodologyPath,
                spread < 0m ? text["CrossedMarket"].Value : null),
            Tile("HighThirtyDays", Price(period?.High), paths.ReferencePriceMethodologyPath),
            Tile("LowThirtyDays", Price(period?.Low), paths.ReferencePriceMethodologyPath),
            Tile("AllTimeHigh", string.Empty, paths.AllTimeHighAndLowMethodologyPath),
            Tile("AllTimeLow", string.Empty, paths.AllTimeHighAndLowMethodologyPath),
            Tile("Volume24Hours", string.Empty, paths.VolumeAndListingsMethodologyPath),

            // The exchange inside a game does not tell how many are for sale.
            Count("Listings", formatter.PricesAreConvertible ? variant.TotalQuantity : 0, paths.VolumeAndListingsMethodologyPath),
            Tile(
                "LiquidityScore",
                score is { } value ? formatter.FormatCount(value, CountContext.Tile) : string.Empty,
                paths.LiquidityScoreMethodologyPath,
                score is { } labelled ? text["Liquidity" + LiquidityScoreCalculator.GetLabel(labelled)].Value : null),
            Tile("MarketCapitalisation", string.Empty, paths.MarketCapitalisationMethodologyPath),
        };

        // The lowest price and the marketplaces are in the comparison above. A number that is not known yet is left out, and without a price there is nothing to tell.
        return variant.LowestPrice is null
            ? null
            : new StatisticsModel(text[formatter.PricesAreConvertible ? "Heading" : "HeadingInGameCurrency"].Value, tiles.Where(tile => tile.Value.Length > 0).ToList());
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
