namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>The largest rises and falls of a game over the same period.</summary>
/// <param name="IsWeek">Whether the period is a week; otherwise it is a day.</param>
/// <param name="Up">The largest rises, the largest first.</param>
/// <param name="Down">The largest falls, the largest first.</param>
public sealed record GameHubMoves(bool IsWeek, IReadOnlyList<GameHubItem> Up, IReadOnlyList<GameHubItem> Down);
