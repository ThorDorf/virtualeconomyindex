using VirtualEconomyIndex.Web.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Pages.Movers.Overview;

/// <summary>One game on <c>/movers/</c>: what rose, then what fell.</summary>
/// <param name="Slug">The slug of the game.</param>
/// <param name="Name">The full name of the game.</param>
/// <param name="WindowText">The window of the moves, such as "this week".</param>
/// <param name="Items">The moves, the rises first.</param>
/// <param name="Links">The full lists of the game, while they are served.</param>
public sealed record MoversOverviewGame(
    string Slug,
    string Name,
    string WindowText,
    IReadOnlyList<GameHubItem> Items,
    IReadOnlyList<MoversOverviewLink> Links)
{
    /// <summary>The identifier of the section of the game.</summary>
    public string SectionIdentifier => "movers-" + Slug;
}
