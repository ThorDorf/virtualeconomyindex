namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>One game of the menu.</summary>
/// <param name="Name">The name of the game.</param>
/// <param name="ShortName">What players call it, for the closed menu on a phone.</param>
/// <param name="Path">The start page of the game, <c>/{slug}/</c>.</param>
/// <param name="PictureUrl">Our own drawing that stands for the game; null for a game without one.</param>
/// <param name="Tint">The colour of the game: the value of <c>data-item-tint</c>.</param>
public sealed record GamesMenuGame(string Name, string ShortName, string Path, string? PictureUrl, string Tint);
