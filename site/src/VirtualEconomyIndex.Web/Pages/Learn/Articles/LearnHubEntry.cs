namespace VirtualEconomyIndex.Web.Pages.Learn.Articles;

/// <summary>One article of the hub.</summary>
public sealed record LearnHubEntry(string Title, string Description, string Path, DateTimeOffset PublishedOn);
