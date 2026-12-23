using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceBrackets;

/// <summary>Matches <c>{listSlug:pricebracket}</c> only for a configured list, so the price lists of the other games keep the same form of address.</summary>
public sealed class ItemPriceBracketRouteConstraint(IOptions<ItemPriceBracketOptions> options) : IRouteConstraint
{
    public const string Name = "pricebracket";

    public bool Match(HttpContext? httpContext, IRouter? route, string routeKey, RouteValueDictionary values, RouteDirection routeDirection)
    {
        ArgumentNullException.ThrowIfNull(values);

        return values.GetValueOrDefault("gameSlug") is string gameSlug
            && values.GetValueOrDefault(routeKey) is string listSlug
            && options.Value.Games.TryGetValue(gameSlug, out var lists)
            && lists.ContainsKey(listSlug);
    }
}
