using System.Globalization;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Pages.Support;

/// <summary>The layout hooks every public page model sets (convention W2 of <c>docs/tasks/WEB-pages.md</c>).</summary>
public static class PublicPageModelExtensions
{
    /// <summary>The prefix of the cache tag of one game (<c>game:{gameIdentifier}</c>, architecture section 3.3).</summary>
    public const string GameCacheTagPrefix = "game:";

    /// <summary>The prefix of the cache tag of the prices of one game (<c>prices:{gameIdentifier}</c>, architecture section 3.3).</summary>
    public const string PricesCacheTagPrefix = "prices:";

    /// <summary>Sets <c>ViewData[LayoutViewDataKeys.PageType]</c>; <paramref name="pageType"/> is one of <see cref="WebPageTypes"/>.</summary>
    public static void SetPageType(this PublicPageModel page, string pageType)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentException.ThrowIfNullOrWhiteSpace(pageType);

        page.ViewData[LayoutViewDataKeys.PageType] = pageType;
    }

    /// <summary>
    /// Sets <c>ViewData[LayoutViewDataKeys.CurrentGameSlug]</c> and adds the two game cache tags
    /// <c>game:{gameIdentifier}</c> and <c>prices:{gameIdentifier}</c> to <see cref="PageMetadata.CacheTags"/>.
    /// </summary>
    public static void SetGame(this PublicPageModel page, string gameSlug, int gameIdentifier)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentException.ThrowIfNullOrWhiteSpace(gameSlug);

        page.ViewData[LayoutViewDataKeys.CurrentGameSlug] = gameSlug;
        var identifier = gameIdentifier.ToString(CultureInfo.InvariantCulture);
        page.Metadata.CacheTags.Add(GameCacheTagPrefix + identifier);
        page.Metadata.CacheTags.Add(PricesCacheTagPrefix + identifier);
    }

    /// <summary>Sets <c>ViewData[LayoutViewDataKeys.HideAdvertising]</c> to true, so no advertising slot is rendered (convention W8).</summary>
    public static void HideAdvertising(this PublicPageModel page)
    {
        ArgumentNullException.ThrowIfNull(page);

        page.ViewData[LayoutViewDataKeys.HideAdvertising] = true;
    }
}
