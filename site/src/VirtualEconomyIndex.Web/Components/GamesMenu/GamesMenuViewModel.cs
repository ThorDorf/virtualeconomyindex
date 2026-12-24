namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>What the menu of the header shows.</summary>
/// <param name="GamesLabel">The word on the closed menu, and the name of the list of games.</param>
/// <param name="Games">The released games.</param>
/// <param name="CurrentGame">The game of the page, one of <paramref name="Games"/>, or null.</param>
/// <param name="Peeking">The other games whose pictures stand on the closed menu, so that nobody has to open it to see that there are more.</param>
/// <param name="ChooseText">What the closed menu says outside a game.</param>
/// <param name="MoreText">How many other games there are.</param>
/// <param name="AllGamesText">The text of the link to the page with every game.</param>
/// <param name="AllGamesPath">Its target.</param>
public sealed record GamesMenuViewModel(
    string GamesLabel,
    IReadOnlyList<GamesMenuGame> Games,
    GamesMenuGame? CurrentGame,
    IReadOnlyList<GamesMenuGame> Peeking,
    string ChooseText,
    string MoreText,
    string AllGamesText,
    string AllGamesPath);
