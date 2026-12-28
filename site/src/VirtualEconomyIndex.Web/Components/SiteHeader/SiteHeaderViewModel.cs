using VirtualEconomyIndex.Web.Components.GamesMenu;
using VirtualEconomyIndex.Web.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Components.SiteHeader;

/// <summary>The data the header view prints (design document section 3.2).</summary>
/// <param name="SiteName">The name of the site.</param>
/// <param name="HomePath">The start page.</param>
/// <param name="Games">The released games.</param>
/// <param name="CurrentGame">The game of the page, one of <paramref name="Games"/>, or null.</param>
/// <param name="NavigationLabel">The accessible name of the links in the bar.</param>
/// <param name="HomeLink">The start page of the game or of the site: first in the menu, and at the foot of a phone.</param>
/// <param name="MainLinks">The words of the bar, on a phone the first of them at the foot of the window.</param>
/// <param name="MoreLinks">Every other page, behind "More" in the bar and below the games on a phone.</param>
/// <param name="MoreLabel">The accessible name of that list.</param>
/// <param name="SearchItems">Known items of the game, which the open search shows before anything is typed.</param>
/// <param name="SignInPath">The target of the sign-in link; null while accounts are switched off, and the link is then left out.</param>
/// <param name="SearchLabel">The word on the button that opens the search.</param>
/// <param name="ProfileLabel">The text of the sign-in link.</param>
public sealed record SiteHeaderViewModel(
    string SiteName,
    string HomePath,
    IReadOnlyList<GamesMenuGame> Games,
    GamesMenuGame? CurrentGame,
    string NavigationLabel,
    SiteHeaderLink HomeLink,
    IReadOnlyList<SiteHeaderLink> MainLinks,
    IReadOnlyList<SiteHeaderLink> MoreLinks,
    string MoreLabel,
    IReadOnlyList<GameHubItem> SearchItems,
    string? SignInPath,
    string SearchLabel,
    string ProfileLabel);
