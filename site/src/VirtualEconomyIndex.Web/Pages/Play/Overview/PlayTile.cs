using VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

namespace VirtualEconomyIndex.Web.Pages.Play.Overview;

/// <summary>A game to play, shown with the items of its first question of today.</summary>
/// <param name="Key">The beginning of its two texts, name and question.</param>
/// <param name="Path">Its page.</param>
/// <param name="Sides">What stands beside each other in the question.</param>
public sealed record PlayTile(string Key, string Path, IReadOnlyList<PlayTileSide> Sides);

/// <summary>One side of a question: its pictures on one colour.</summary>
/// <param name="Hue">0 to 11.</param>
/// <param name="Pictures">The items.</param>
public sealed record PlayTileSide(int Hue, IReadOnlyList<HigherOrLowerPicture> Pictures);
