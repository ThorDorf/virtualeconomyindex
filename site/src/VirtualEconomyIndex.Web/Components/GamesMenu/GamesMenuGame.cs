namespace VirtualEconomyIndex.Web.Components.GamesMenu;

/// <summary>One game of the menu.</summary>
/// <param name="Slug">The slug of the game, which names its colour.</param>
/// <param name="Name">The name of the game.</param>
/// <param name="Path">The start page of the game, <c>/{slug}/</c>.</param>
/// <param name="ImageKey">The real picture of its best known item; null for a game without one.</param>
/// <param name="FillsTile">True for a picture with a background of its own, which fills its tile.</param>
/// <param name="Tint">The colour of the game: the value of <c>data-item-tint</c>.</param>
/// <param name="LightHue">The hue of the light of the game: the value of <c>data-light</c>.</param>
public sealed record GamesMenuGame(string Slug, string Name, string Path, string? ImageKey, string Tint, bool FillsTile, int LightHue);
