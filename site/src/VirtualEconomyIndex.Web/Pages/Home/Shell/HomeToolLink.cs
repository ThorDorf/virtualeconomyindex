namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>One card of the "Tools" section: the tool's title and one-sentence summary, the path of its page the hue of its ground and its drawing.</summary>
public sealed record HomeToolLink(string Title, string Summary, string Path, int? Tint, string? ImageKey);
