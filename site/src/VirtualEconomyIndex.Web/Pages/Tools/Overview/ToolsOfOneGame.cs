using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.Overview;

/// <summary>The tools that only this game has, or those of the games that have one each.</summary>
/// <param name="Slug">The slug of the game, or a word for the group.</param>
/// <param name="Name">The heading.</param>
/// <param name="Cards">The tools.</param>
/// <param name="CardGameSlugs">The game of each card, in their order: its colour stands behind the picture.</param>
public sealed record ToolsOfOneGame(string Slug, string Name, IReadOnlyList<ToolCard> Cards, IReadOnlyList<string> CardGameSlugs);
