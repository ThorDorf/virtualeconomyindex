using VirtualEconomyIndex.Web.Seo.Routing;

namespace VirtualEconomyIndex.Web.Components.Formatting;

/// <summary>Finds the game in the route of the current request (<c>{gameSlug:game}</c>, architecture section 3.1) and its currency in <see cref="IGameSlugCache"/>.</summary>
public sealed class PageCurrency(IHttpContextAccessor httpContextAccessor, IGameSlugCache gameSlugCache) : IPageCurrency
{
    private const string GameSlugRouteValue = "gameSlug";

    public string? GameCurrencyCode =>
        httpContextAccessor.HttpContext?.Request.RouteValues.TryGetValue(GameSlugRouteValue, out var value) == true && value is string gameSlug
            ? gameSlugCache.GetCurrencyCode(gameSlug)
            : null;
}
