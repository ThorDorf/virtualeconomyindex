namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>What the menu of the header shows.</summary>
/// <param name="GamesLabel">The word on the closed menu, and the name of the list of games.</param>
/// <param name="Games">The released games.</param>
/// <param name="CurrentGame">The game of the page, one of <paramref name="Games"/>, or null.</param>
/// <param name="SignInLabel">The text of the sign-in link.</param>
/// <param name="SignInPath">The target of the sign-in link, which has no room in the bar of a phone; null while accounts are switched off.</param>
public sealed record GamesMenuViewModel(
    string GamesLabel,
    IReadOnlyList<GamesMenuGame> Games,
    GamesMenuGame? CurrentGame,
    string SignInLabel,
    string? SignInPath);
