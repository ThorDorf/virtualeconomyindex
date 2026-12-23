using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Pages.TradingCardLists.List;

/// <summary>
/// Matches only the address of a configured list of cards, so the price lists and the gainers of the other games keep the same form of
/// address: <c>{listSlug:cardlist}</c> for a list under its own name, <c>{gameSlug:cardlist}</c> for the gainers of a card game.
/// </summary>
public sealed class TradingCardListRouteConstraint(IOptions<TradingCardListOptions> options) : IRouteConstraint
{
    public const string Name = "cardlist";

    public bool Match(HttpContext? httpContext, IRouter? route, string routeKey, RouteValueDictionary values, RouteDirection routeDirection)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (values.GetValueOrDefault("gameSlug") is not string gameSlug)
        {
            return false;
        }

        var gainers = options.Value.GainersSlugOf(gameSlug);
        return routeKey == "gameSlug"
            ? gainers is not null
            : values.GetValueOrDefault(routeKey) is string listSlug && listSlug != gainers && options.Value.SlugsOf(gameSlug).Contains(listSlug);
    }
}
