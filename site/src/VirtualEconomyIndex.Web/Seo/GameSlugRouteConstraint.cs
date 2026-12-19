using VirtualEconomyIndex.Web.Seo.Routing;

namespace VirtualEconomyIndex.Web.Seo;

/// <summary>Matches the <c>{gameSlug:game}</c> route token only for slugs of released games (architecture section 3.1 rule 1, decision URL-1).</summary>
public sealed class GameSlugRouteConstraint(IGameSlugCache gameSlugCache) : IRouteConstraint
{
    public bool Match(
        HttpContext? httpContext,
        IRouter? route,
        string routeKey,
        RouteValueDictionary values,
        RouteDirection routeDirection)
    {
        ArgumentNullException.ThrowIfNull(values);

        return values.TryGetValue(routeKey, out var value)
            && value is string slug
            && gameSlugCache.Contains(slug);
    }
}
