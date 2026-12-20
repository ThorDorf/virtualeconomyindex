namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>One link of the "Tools" section: the tool's title and one-sentence summary and the path of its page.</summary>
public sealed record HomeToolLink(string Title, string Summary, string Path);
