using VirtualEconomyIndex.Web.Seo.Routing;

namespace VirtualEconomyIndex.Web.Components.Formatting;

/// <summary>
/// Finds the game of the current request and its currency in <see cref="IGameSlugCache"/>. The game is in the route
/// (<c>{gameSlug:game}</c>, architecture section 3.1), or in the definition of the index that the route names (<c>/indexes/{indexSlug}/</c>).
/// </summary>
public sealed class PageCurrency(IHttpContextAccessor httpContextAccessor, IGameSlugCache gameSlugCache, IConfiguration configuration) : IPageCurrency
{
    private const string GameSlugRouteValue = "gameSlug";
    private const string IndexSlugRouteValue = "indexSlug";

    public string? GameCurrencyCode
    {
        get
        {
            var routeValues = httpContextAccessor.HttpContext?.Request.RouteValues;
            var gameSlug = routeValues?[GameSlugRouteValue] as string
                ?? (routeValues?[IndexSlugRouteValue] is string indexSlug ? configuration[$"Indexes:Definitions:{indexSlug}:GameSlug"] : null);
            return gameSlug is null ? null : gameSlugCache.GetCurrencyCode(gameSlug);
        }
    }
}
