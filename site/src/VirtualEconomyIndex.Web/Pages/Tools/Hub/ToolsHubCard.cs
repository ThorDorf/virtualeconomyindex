namespace VirtualEconomyIndex.Web.Pages.Tools.Hub;

/// <summary>One tool as the tools hub prints it: a link to the tool page, its title, its one-sentence summary, its colour and its drawing.</summary>
public sealed record ToolsHubCard(string Url, string Title, string Summary, int? Tint, string? ImageKey = null);
