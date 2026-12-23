using VirtualEconomyIndex.Web.Components.GamesMenu;

namespace VirtualEconomyIndex.Web.Pages.Tools.Overview;

/// <summary>A tool that several games have, with the way to it in each of them.</summary>
public sealed record ToolOfEveryGame(string ToolSlug, string Title, IReadOnlyList<GamesMenuGame> Games);
