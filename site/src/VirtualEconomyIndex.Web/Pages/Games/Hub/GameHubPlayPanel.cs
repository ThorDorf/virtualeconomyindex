namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>A game to play, with items of the game it stands on.</summary>
/// <param name="Question">What it asks, such as "Which costs more?".</param>
/// <param name="Path">Its page.</param>
/// <param name="Items">The items it shows.</param>
public sealed record GameHubPlayPanel(string Question, string Path, IReadOnlyList<GameHubItem> Items);
