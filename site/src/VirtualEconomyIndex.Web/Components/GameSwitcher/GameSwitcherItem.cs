namespace VirtualEconomyIndex.Web.Components.GameSwitcher;

/// <summary>One link of the game menu.</summary>
/// <param name="Label">The visible text of the link.</param>
/// <param name="Url">The target: <c>/</c> for all games, otherwise <c>/{slug}/</c>.</param>
/// <param name="IsCurrent">Whether the link is the page the visitor is on (<c>aria-current="page"</c>).</param>
public sealed record GameSwitcherItem(string Label, string Url, bool IsCurrent);
