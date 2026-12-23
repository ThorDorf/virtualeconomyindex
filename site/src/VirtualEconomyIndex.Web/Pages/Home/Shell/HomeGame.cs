namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>A game a visitor can choose, with its best known item, which also stands on the stage while the game is pointed at.</summary>
/// <param name="Slug">The slug of the game.</param>
/// <param name="Name">The name of the game.</param>
/// <param name="Path">Its start page.</param>
/// <param name="ImageKey">The picture of its icon, or null.</param>
/// <param name="FillsTile">True for a picture with a background of its own.</param>
/// <param name="LightHue">The hue of the light behind its item.</param>
/// <param name="Star">Its best known item, or null while it has no price or no picture.</param>
public sealed record HomeGame(string Slug, string Name, string Path, string? ImageKey, bool FillsTile, int LightHue, HomeStar? Star);
