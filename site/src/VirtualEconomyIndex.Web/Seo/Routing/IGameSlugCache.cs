namespace VirtualEconomyIndex.Web.Seo.Routing;

/// <summary>The slugs of the released games, used by the <c>{gameSlug:game}</c> route constraint.</summary>
public interface IGameSlugCache
{
    /// <summary>Returns <c>true</c> when <paramref name="slug"/> equals a released game slug (ordinal comparison). Returns <c>false</c> before the first successful load.</summary>
    bool Contains(string slug);

    /// <summary>The code of the own currency of a released game whose prices are in it; null for every other game.</summary>
    string? GetCurrencyCode(string slug) => null;
}
