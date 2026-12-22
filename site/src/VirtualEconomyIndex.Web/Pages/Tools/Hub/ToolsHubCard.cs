namespace VirtualEconomyIndex.Web.Pages.Tools.Hub;

/// <summary>One tool as the tools hub prints it: a link to the tool page, its title its one-sentence summary and its colour.</summary>
public sealed record ToolsHubCard(string Url, string Title, string Summary, int? Tint);
