using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Components.SiteHeader;

/// <summary>The data the header view prints (design document section 3.2).</summary>
/// <param name="SiteName">The name of the site.</param>
/// <param name="HomePath">The start page.</param>
/// <param name="MarkLogoPath">The mark beside the name.</param>
/// <param name="Games">The released games.</param>
/// <param name="CurrentGamePath">The start page of the game of the page, or null.</param>
/// <param name="NavigationLabel">The accessible name of the links in the bar.</param>
/// <param name="GameLinks">The pages of the current game; empty on a page of no game, and while the start page is its only one.</param>
/// <param name="SiteLinks">The pages that belong to no game.</param>
/// <param name="SignInLabel">The text of the sign-in link.</param>
/// <param name="SignInPath">The target of the sign-in link; null while accounts are switched off, and the link is then left out.</param>
public sealed record SiteHeaderViewModel(
    string SiteName,
    string HomePath,
    string MarkLogoPath,
    IReadOnlyList<NavigationEntry> Games,
    string? CurrentGamePath,
    string NavigationLabel,
    IReadOnlyList<SiteHeaderLink> GameLinks,
    IReadOnlyList<SiteHeaderLink> SiteLinks,
    string SignInLabel,
    string? SignInPath)
{
    /// <summary>The links in the bar: those of the game, or those of the site on a page of no game or of a game that has no pages to name yet.</summary>
    public IReadOnlyList<SiteHeaderLink> BarLinks => GameLinks.Count == 0 ? SiteLinks : GameLinks;
}
