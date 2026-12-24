using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.Overview;

/// <summary>The tools that only this game has, or those of the games that have one each.</summary>
public sealed record ToolsOfOneGame(string Slug, string Name, IReadOnlyList<ToolCard> Cards);
