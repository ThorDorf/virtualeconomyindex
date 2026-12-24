using VirtualEconomyIndex.Web.Components.GamesMenu;

namespace VirtualEconomyIndex.Web.Components.SiteHeader;

/// <summary>The data the header view prints (design document section 3.2).</summary>
/// <param name="SiteName">The name of the site.</param>
/// <param name="HomePath">The start page.</param>
/// <param name="MarkLogoPath">The mark beside the name.</param>
/// <param name="Games">The released games.</param>
/// <param name="CurrentGame">The game of the page, one of <paramref name="Games"/>, or null.</param>
/// <param name="NavigationLabel">The accessible name of the links in the bar.</param>
/// <param name="MainLinks">The words of the bar, on a phone at the foot of the window: in a game its start page, database, prices that moved and games to play.</param>
/// <param name="MoreLinks">Everything else, behind the word "More"; empty outside a game.</param>
/// <param name="MoreLabel">That word.</param>
/// <param name="SignInPath">The target of the sign-in link; null while accounts are switched off, and the link is then left out.</param>
/// <param name="SearchPath">The search page, for the header of the front page.</param>
/// <param name="SearchLabel">The accessible name of the link to it.</param>
/// <param name="ProfileLabel">The text of the sign-in link.</param>
public sealed record SiteHeaderViewModel(
    string SiteName,
    string HomePath,
    string MarkLogoPath,
    IReadOnlyList<GamesMenuGame> Games,
    GamesMenuGame? CurrentGame,
    string NavigationLabel,
    IReadOnlyList<SiteHeaderLink> MainLinks,
    IReadOnlyList<SiteHeaderLink> MoreLinks,
    string MoreLabel,
    string? SignInPath,
    string SearchPath,
    string SearchLabel,
    string ProfileLabel);
