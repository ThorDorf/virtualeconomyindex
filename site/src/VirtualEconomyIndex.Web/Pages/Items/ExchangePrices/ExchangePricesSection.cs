using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.RouteMap;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.RouteMaps;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.ExchangePrices;

/// <summary>
/// The price in each market of a game that has several of its own, cheapest first: the data centres of Final Fantasy XIV, the trade
/// hubs of EVE Online. They are places in the game, so there is no link to a shop. A game with one market has no such section, but
/// a price that players reported in one market only has: the visitor must see where and when.
/// </summary>
public sealed class ExchangePricesSection(IDisplayFormatter formatter, IStringLocalizer<ExchangePricesSection> text, RouteMapBuilder routeMaps) : IPageSection<ItemPageContext>
{
    private const int MinimumMarkets = 2;

    /// <summary>The heading of the first thing the section shows.</summary>
    public const string HeadingIdentifier = "exchange-prices-heading";

    public int Order => 550;

    public string PartialPath => "~/Pages/Items/ExchangePrices/_ExchangePrices.cshtml";

    public ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (formatter.PricesAreConvertible || context.Comparison is not { Rows.Count: > 0 } comparison
            || (comparison.Rows.Count < MinimumMarkets && comparison.Rows[0].ReportedAtUtc is null))
        {
            return ValueTask.FromResult<object?>(null);
        }

        var gameSlug = context.Item.Game.Slug;
        var rows = comparison.Rows
            .OrderBy(row => row.ListedAsk.Amount)
            .Select(row => new ExchangePriceRow(
                row.MarketplaceName,
                formatter.FormatPrice(row.ListedAsk.Amount),
                row.HighestBuyOrderPrice is { } bid ? formatter.FormatPrice(bid.Amount) : null,
                new DateTimeOffset(DateTime.SpecifyKind(row.ReportedAtUtc ?? row.ListedAsk.ObservedAtUtc, DateTimeKind.Utc))))
            .ToList();

        List<ColumnDefinition> columns =
        [
            new("market", text["ColumnMarket." + gameSlug].Value),
            new("price", text["ColumnPrice"].Value, Numeric: true),
        ];
        if (rows.Any(row => row.HighestBuyOrder is not null))
        {
            columns.Add(new("bid", text["ColumnHighestBuyOrder"].Value, Numeric: true));
        }

        columns.Add(new("updated", text["ColumnUpdated"].Value, Numeric: true, Priority: 2));
        var map = routeMaps.Build(gameSlug, comparison.Rows, context.SelectedVariant?.ReferencePrice?.Amount);
        var actions = new List<ItemFrontAction> { new(text["BuyAction", map?.From?.AskText ?? rows[0].LowestPrice].Value, Place(text["BuyActionNote", map?.From?.Name ?? rows[0].Market].Value, map?.From), HeadingIdentifier) };
        // A price that players saw long ago promises nothing; the map below still shows the trip.
        if (map is { From.IsFaint: false, To: { IsFaint: false } target, ProfitText: { } profit })
        {
            actions.Add(new(text["TripAction", profit].Value, Place(text.ForGame("TripActionNote", gameSlug, target.Name), target), HeadingIdentifier));
        }

        return ValueTask.FromResult<object?>(new ExchangePricesSectionModel(text["Heading." + gameSlug].Value, text["Note." + gameSlug].Value, columns, rows, actions, map));
    }

    /// <summary>The place, and how long ago a player saw its price where players report them.</summary>
    private static string Place(string place, RouteMapHub? hub) => hub?.AgeText is { } age ? place + ", " + age : place;
}

/// <summary>The model of <c>_ExchangePrices.cshtml</c>.</summary>
public sealed record ExchangePricesSectionModel(string Heading, string Note, IReadOnlyList<ColumnDefinition> Columns, IReadOnlyList<ExchangePriceRow> Rows, IReadOnlyList<ItemFrontAction> FrontActions, RouteMapContent? Map = null) : IItemFrontActions;

/// <summary>One market: its name, its lowest price, its highest buy order when it has them, and when a player or the source last saw that.</summary>
public sealed record ExchangePriceRow(string Market, string LowestPrice, string? HighestBuyOrder, DateTimeOffset ObservedAt);
