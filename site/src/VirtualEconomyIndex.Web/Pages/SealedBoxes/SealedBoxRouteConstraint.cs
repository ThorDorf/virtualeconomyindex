using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Pages.SealedBoxes;

/// <summary>Matches only the categories with a list of boxes by set, so every other category keeps the general list.</summary>
public sealed class SealedBoxRouteConstraint(IOptions<SealedBoxOptions> options) : IRouteConstraint
{
    public const string Name = "sealedboxes";

    public bool Match(HttpContext? httpContext, IRouter? route, string routeKey, RouteValueDictionary values, RouteDirection routeDirection)
    {
        ArgumentNullException.ThrowIfNull(values);
        return values.GetValueOrDefault("gameSlug") is string gameSlug
            && values.GetValueOrDefault(routeKey) is string categorySlug
            && options.Value.Games.TryGetValue(gameSlug, out var kinds)
            && kinds.ContainsKey(categorySlug);
    }
}
