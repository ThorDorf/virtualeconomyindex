using VirtualEconomyIndex.Web.Components.SiteHeader;

namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>What the menu of the header shows.</summary>
/// <param name="Header">The header it stands in, with the games and the pages.</param>
/// <param name="GamesLabel">The accessible name of the list of games.</param>
/// <param name="AllGamesText">What the closed menu says outside a game.</param>
public sealed record GamesMenuViewModel(SiteHeaderViewModel Header, string GamesLabel, string AllGamesText);
