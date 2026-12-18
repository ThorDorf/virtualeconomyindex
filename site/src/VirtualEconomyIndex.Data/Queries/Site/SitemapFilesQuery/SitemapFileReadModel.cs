namespace VirtualEconomyIndex.Data.Queries.Site;

/// <summary>One sitemap file: its name, the newest content change of its pages (<c>lastmod</c>) and its URL count.</summary>
public sealed record SitemapFileReadModel(string FileName, DateTime LastModifiedUtc, int UrlCount);
