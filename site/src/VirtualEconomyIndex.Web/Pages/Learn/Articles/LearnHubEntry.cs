namespace VirtualEconomyIndex.Web.Pages.Learn.Articles;

/// <summary>One article of the hub. <see cref="ReadingTimeMinutes"/> is <c>null</c> when the article's file cannot be read.</summary>
public sealed record LearnHubEntry(string Title, string Description, string Path, DateTimeOffset PublishedOn, int? ReadingTimeMinutes);
