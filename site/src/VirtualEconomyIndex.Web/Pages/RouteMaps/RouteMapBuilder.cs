using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.RouteMap;

namespace VirtualEconomyIndex.Web.Pages.RouteMaps;

/// <summary>
/// Builds the map of the markets inside a game. A trip buys for the lowest offer of one market and sells to the highest buy order
/// of another: both stand now, so only the sales tax is due and no broker fee. In a game whose source knows few buy orders it sells
/// with an offer at the lowest price of the other market instead (<see cref="RouteMapGameOptions.SellsByOffer"/>).
/// </summary>
public sealed class RouteMapBuilder(
    ITradeRouteQuery routeQuery,
    IMarketplaceComparisonQuery comparisonQuery,
    IDisplayFormatter formatter,
    IStringLocalizer<RouteMapBuilder> text,
    IOptions<RouteMapOptions> options,
    TimeProvider timeProvider)
{
    private const int MinimumHubs = 2;

    /// <summary>The map for one item, or null when the game has no map or fewer than two markets have a price.</summary>
    /// <param name="gameSlug">The slug of the game.</param>
    /// <param name="rows">The prices of the item in every market.</param>
    /// <param name="referencePrice">The reference price of the item, which tells odd offers apart.</param>
    /// <param name="onlyRecent">True to end the trip only where the price is not faint, as the page of the game does.</param>
    public RouteMapContent? Build(string gameSlug, IReadOnlyList<MarketplaceComparisonRowReadModel> rows, decimal? referencePrice = null, bool onlyRecent = false)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (options.Value.Games.GetValueOrDefault(gameSlug) is not { } game)
        {
            return null;
        }

        var placed = rows.Where(row => game.Hubs.ContainsKey(row.MarketplaceConnectorName)).ToList();
        if (placed.Count < MinimumHubs)
        {
            return null;
        }

        var hubs = placed.ToDictionary(
            row => row.MarketplaceConnectorName,
            row => new RouteMapHub(
                row.MarketplaceName,
                game.Hubs[row.MarketplaceConnectorName].X,
                game.Hubs[row.MarketplaceConnectorName].Y,
                row.ListedAsk.Amount,
                game.SellsByOffer ? row.ListedAsk.Amount : row.HighestBuyOrderPrice?.Amount,
                formatter.FormatMarketValue(row.ListedAsk.Amount),
                AgeText(row.ReportedAtUtc),
                Age(row.ReportedAtUtc) > TimeSpan.FromMinutes(game.FaintAfterMinutes)),
            StringComparer.Ordinal);
        var map = new RouteMapContent(
            gameSlug,
            text["HeadingNoTrip." + gameSlug].Value,
            string.Empty,
            [.. hubs.Values],
            game.Width,
            game.Height,
            game.SaleTaxPercent,
            Jumps(game, hubs),
            " " + game.Currency,
            FractionDigits: game.FractionDigits,
            EmptyPlaces: [.. game.Hubs.Where(place => place.Value.Name is not null && !hubs.ContainsKey(place.Key)).Select(place => new RouteMapEmptyPlace(place.Value.Name!, place.Value.X, place.Value.Y))]);

        var sources = hubs.Values.Where(hub => !(onlyRecent && hub.IsFaint) && !IsTooLow(hub.Ask, referencePrice, game)).ToList();
        var targets = hubs.Values.Where(hub => !(onlyRecent && hub.IsFaint) && !IsTooHigh(hub.Bid, referencePrice, game)).ToList();
        var trips = sources
            .SelectMany(from => targets.Where(to => to != from && to.Bid is not null).Select(to => (From: from, To: to, Profit: Profit(from.Ask, to.Bid!.Value, game))))
            .OrderByDescending(trip => trip.Profit)
            .ToList();
        if (trips.Count > 0 && trips[0] is { Profit: > 0m } best)
        {
            return map with
            {
                Heading = text["Heading." + gameSlug].Value,
                Lead = text[
                    "Trip." + gameSlug,
                    best.From.Name,
                    best.From.AskText,
                    best.To.Name,
                    formatter.FormatMarketValue(best.To.Bid!.Value),
                    map.Jumps.GetValueOrDefault(JumpKey(best.From.Name, best.To.Name))].Value,
                From = best.From,
                To = best.To,
                ProfitText = formatter.FormatMarketValue(best.Profit),
            };
        }

        var cheapest = (sources.Count > 0 ? sources : [.. hubs.Values]).MinBy(hub => hub.Ask)!;
        var buyer = targets.Where(hub => hub != cheapest && hub.Bid is not null).MaxBy(hub => hub.Bid);
        return map with
        {
            Lead = buyer is null
                ? text["NoOrder." + gameSlug, cheapest.Name, cheapest.AskText].Value
                : text["NoTrip." + gameSlug, cheapest.Name, cheapest.AskText, buyer.Name, formatter.FormatMarketValue(buyer.Bid!.Value)].Value,
        };
    }

    /// <summary>The best trip of a game now and the next ones, or null when the game has no map or nothing pays.</summary>
    public async Task<RouteMapPageModel?> BuildForGameAsync(string gameSlug, CancellationToken cancellationToken)
    {
        if (options.Value.Games.GetValueOrDefault(gameSlug) is not { } game)
        {
            return null;
        }

        var routes = await routeQuery.GetBestAsync(gameSlug, game.SaleTaxPercent, game.MinimumQuantity, new TradeRouteRules(game.SellsByOffer, game.MaximumPriceRatio, game.MinimumTradedDays, game.FaintAfterMinutes), options.Value.MoreTripCount + 1, cancellationToken);
        if (routes.Count == 0
            || await comparisonQuery.GetAsync(routes[0].VariantIdentifier, cancellationToken) is not { } comparison
            || Build(gameSlug, comparison.Rows, routes[0].ReferencePrice, onlyRecent: true) is not { From: not null } map)
        {
            return null;
        }

        return new RouteMapPageModel(
            map with { ItemName = routes[0].ItemName, ItemUrl = routes[0].PagePath },
            text["MoreTrips." + gameSlug].Value,
            text["MoreTripsNote." + gameSlug].Value,
            routes.Skip(1)
                .Select(route => new RouteTrip(
                    route.ItemName,
                    route.PagePath,
                    text["Route." + gameSlug, route.BuyMarketName, route.SellMarketName].Value,
                    formatter.FormatMarketValue(route.Profit)))
                .ToList(),
            game.OpensPage);
    }

    /// <summary>The key of a pair of places, the same in both directions; the script builds it the same way.</summary>
    internal static string JumpKey(string first, string second) =>
        string.CompareOrdinal(first, second) < 0 ? first + "|" + second : second + "|" + first;

    private static bool IsTooLow(decimal price, decimal? referencePrice, RouteMapGameOptions game) =>
        game.MaximumPriceRatio > 0m && referencePrice is { } reference && price * game.MaximumPriceRatio < reference;

    private static bool IsTooHigh(decimal? price, decimal? referencePrice, RouteMapGameOptions game) =>
        game.MaximumPriceRatio > 0m && referencePrice is { } reference && price > reference * game.MaximumPriceRatio;

    private TimeSpan? Age(DateTime? reportedAtUtc) => reportedAtUtc is { } reported ? timeProvider.GetUtcNow().UtcDateTime - reported : null;

    private string? AgeText(DateTime? reportedAtUtc) => Age(reportedAtUtc) switch
    {
        null => null,
        { TotalHours: < 1 } => text["SeenThisHour"].Value,
        { } age => text["SeenHoursAgo", (int)age.TotalHours].Value,
    };

    private static decimal Profit(decimal ask, decimal bid, RouteMapGameOptions game) => bid * (1m - game.SaleTaxPercent / 100m) - ask;

    private static Dictionary<string, int> Jumps(RouteMapGameOptions game, Dictionary<string, RouteMapHub> hubs) =>
        (from place in game.Hubs
         from jump in place.Value.Jumps
         where hubs.ContainsKey(place.Key) && hubs.ContainsKey(jump.Key)
         select (Key: JumpKey(hubs[place.Key].Name, hubs[jump.Key].Name), jump.Value))
        .ToDictionary(jump => jump.Key, jump => jump.Value, StringComparer.Ordinal);
}
