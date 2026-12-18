namespace VirtualEconomyIndex.Data.Queries.Home;

/// <summary>One article for the latest content strip.</summary>
public sealed record HomePageArticleReadModel(string Title, string Path, DateOnly? PublishedOn);
