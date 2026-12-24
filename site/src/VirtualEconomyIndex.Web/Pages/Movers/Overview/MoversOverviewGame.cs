namespace VirtualEconomyIndex.Web.Pages.Movers.Overview;

/// <summary>One game on <c>/movers/</c>: the rise and the fall with the most money in them, large and side by side, and a few more moves.</summary>
/// <param name="Slug">The slug of the game.</param>
/// <param name="Name">The full name of the game.</param>
/// <param name="WindowText">The window of the moves, such as "this week".</param>
/// <param name="Tiles">The moves; the first two stand large.</param>
/// <param name="Links">The full lists of the game, while they are served.</param>
public sealed record MoversOverviewGame(
    string Slug,
    string Name,
    string WindowText,
    IReadOnlyList<MoversOverviewTile> Tiles,
    IReadOnlyList<MoversOverviewLink> Links)
{
    /// <summary>The identifier of the section of the game.</summary>
    public string SectionIdentifier => "movers-" + Slug;
}
