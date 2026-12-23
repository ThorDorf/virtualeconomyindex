using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Pages.TradingCardLists.List;

/// <summary>Matches <c>{listSlug:cardlist}</c> only for a configured list of cards, so the price lists of the other games keep the same form of address.</summary>
public sealed class TradingCardListRouteConstraint(IOptions<TradingCardListOptions> options) : IRouteConstraint
{
    public const string Name = "cardlist";

    public bool Match(HttpContext? httpContext, IRouter? route, string routeKey, RouteValueDictionary values, RouteDirection routeDirection)
    {
        ArgumentNullException.ThrowIfNull(values);

        return values.TryGetValue("gameSlug", out var game)
            && values.TryGetValue(routeKey, out var list)
            && game is string gameSlug
            && list is string listSlug
            && options.Value.Games.TryGetValue(gameSlug, out var lists)
            && lists.ContainsKey(listSlug);
    }
}
