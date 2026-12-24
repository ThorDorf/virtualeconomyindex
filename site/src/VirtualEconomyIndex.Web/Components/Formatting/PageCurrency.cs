using VirtualEconomyIndex.Web.Seo.Routing;

namespace VirtualEconomyIndex.Web.Components.Formatting;

/// <summary>
/// Finds the game of the current request and its currency in <see cref="IGameSlugCache"/>. The game is in the route
/// (<c>{gameSlug:game}</c>, architecture section 3.1), or in the definition of the index that the route names (<c>/indexes/{indexSlug}/</c>).
/// A text about one game, such as an article under <c>/learn/</c>, names its game with <see cref="UseGameOfText"/>.
/// </summary>
public sealed class PageCurrency(IHttpContextAccessor httpContextAccessor, IGameSlugCache gameSlugCache, IConfiguration configuration) : IPageCurrency
{
    private const string GameSlugRouteValue = "gameSlug";
    private const string IndexSlugRouteValue = "indexSlug";

    private static readonly AsyncLocal<string?> GameSlugOfText = new();

    public string? GameCurrencyCode
    {
        get
        {
            var routeValues = httpContextAccessor.HttpContext?.Request.RouteValues;
            var gameSlug = GameSlugOfText.Value
                ?? routeValues?[GameSlugRouteValue] as string
                ?? (routeValues?[IndexSlugRouteValue] is string indexSlug ? configuration[$"Indexes:Definitions:{indexSlug}:GameSlug"] : null);
            return gameSlug is null ? null : gameSlugCache.GetCurrencyCode(gameSlug);
        }
    }

    /// <summary>
    /// The prices written from here on are in the currency of this game; null keeps the game of the page. It holds until the
    /// asynchronous method that calls it returns.
    /// </summary>
    public static void UseGameOfText(string? gameSlug) => GameSlugOfText.Value = gameSlug;
}
