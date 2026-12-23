namespace VirtualEconomyIndex.Web.Pages.Indexes;

/// <summary>One index on its own coloured ground: the real pictures of what it holds, one large number and its line.</summary>
/// <param name="Url">The index page.</param>
/// <param name="Game">The game, such as "Old School RuneScape".</param>
/// <param name="Title">What the index is about in the words of a player, such as "Raid gear".</param>
/// <param name="Pictures">The picture keys, the heaviest item first.</param>
/// <param name="Tint">The hue step of the ground.</param>
/// <param name="Number">The large number: the change over the days of the line, or the level while there is no line.</param>
/// <param name="Icon">The arrow before the number; null for a level.</param>
/// <param name="Window">The days the change covers, such as "in 90 days"; null for a level.</param>
/// <param name="Level">The level beside the change, such as "3.93B gp"; null when the level is the number.</param>
/// <param name="Line">The line and its ground; null while there are too few days.</param>
public sealed record IndexPanel(
    string Url,
    string Game,
    string Title,
    IReadOnlyList<string> Pictures,
    int Tint,
    string Number,
    string? Icon,
    string? Window,
    string? Level,
    IndexPanelLine? Line);

/// <summary>The points of an SVG line of <see cref="Width"/> by <see cref="Height"/> and of the ground below it.</summary>
public sealed record IndexPanelLine(string LinePoints, string GroundPoints)
{
    public const int Width = 1000;
    public const int Height = 100;

    /// <summary>The empty edge the renderer leaves around the line; the line runs to both edges of the panel without it.</summary>
    public const int Padding = 2;

    public static string ViewBox { get; } = $"{Padding} 0 {Width - (2 * Padding)} {Height}";
}
