namespace VirtualEconomyIndex.Data.Queries.Site;

/// <summary>One URL of a sitemap: its path and the time its content last changed (<c>lastmod</c>).</summary>
public sealed record SitemapUrlReadModel(string Path, DateTime LastModifiedUtc);
