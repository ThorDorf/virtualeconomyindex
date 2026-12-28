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

    /// <summary>The days a visitor of the front page can choose, the shortest first.</summary>
    public static IReadOnlyList<int> Spans { get; } = [7, 30, 90];

    /// <summary>What it did in each of <see cref="Spans"/>, in the same order; fewer when it is too young.</summary>
    public IReadOnlyList<GearSetSpan> Moves { get; init; } = [];

    public static string ViewBox { get; } = $"0 0 {LineWidth} {LineHeight}";
}

/// <summary>What a set did in a span of days.</summary>
/// <param name="Days">The days it really covers: fewer than asked for when the set is younger.</param>
/// <param name="IsShort">Whether it covers clearly fewer days than asked for.</param>
/// <param name="ChangePercent">From the first to the last day.</param>
/// <param name="Line">The points of an SVG line in <see cref="GearSet.ViewBox"/>.</param>
/// <param name="StartHeight">Where the first day stands in it, from the top.</param>
public sealed record GearSetSpan(int Days, bool IsShort, decimal ChangePercent, string Line, string StartHeight);
