using VirtualEconomyIndex.Web.Components.SiteHeader;

namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>What the menu of the header shows.</summary>
/// <param name="GamesLabel">The word on the closed menu on a page of no game, and the name of the list of games.</param>
/// <param name="SiteLabel">The accessible name of the links that belong to no game.</param>
/// <param name="CurrentGame">The game of the page, one of <paramref name="Games"/>, or null.</param>
/// <param name="GameLinks">The pages of that game.</param>
/// <param name="SiteLinks">The pages that belong to no game.</param>
/// <param name="Games">The released games.</param>
/// <param name="SignInLabel">The text of the sign-in link.</param>
/// <param name="SignInPath">The target of the sign-in link; null while accounts are switched off.</param>
public sealed record GamesMenuViewModel(
    string GamesLabel,
    string SiteLabel,
    GamesMenuGame? CurrentGame,
    IReadOnlyList<SiteHeaderLink> GameLinks,
    IReadOnlyList<SiteHeaderLink> SiteLinks,
    IReadOnlyList<GamesMenuGame> Games,
    string SignInLabel,
    string? SignInPath);
