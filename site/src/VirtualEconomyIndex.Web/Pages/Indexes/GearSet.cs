namespace VirtualEconomyIndex.Web.Pages.Indexes;

/// <summary>An index as a player sees it: a set of items and what all of it costs.</summary>
/// <param name="Slug">The slug of the index.</param>
/// <param name="Url">Its page.</param>
/// <param name="GameSlug">The game, or an empty text for an index of several.</param>
/// <param name="GameName">The name of the game.</param>
/// <param name="Title">What is in it, such as "Raid gear".</param>
/// <param name="Pictures">The picture keys, the heaviest item first.</param>
/// <param name="LevelText">What it costs, or its points.</param>
/// <param name="ChangePercent">The change over a week, or null without a close a week ago.</param>
/// <param name="Line">The points of an SVG line of <see cref="LineWidth"/> by <see cref="LineHeight"/>; null with too few days.</param>
/// <param name="IsCost">Whether the level is what the set costs; otherwise it is in points.</param>
public sealed record GearSet(
    string Slug,
    string Url,
    string GameSlug,
    string GameName,
    string Title,
    IReadOnlyList<string> Pictures,
    string LevelText,
    decimal? ChangePercent,
    string? Line,
    bool IsCost)
{
    public const int LineWidth = 120;
    public const int LineHeight = 40;

    public static string ViewBox { get; } = $"0 0 {LineWidth} {LineHeight}";
}
