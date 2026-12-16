namespace VirtualEconomyIndex.Web.Seo.Sitemaps;

/// <summary>One URL of a sitemap file: the site-relative path and its last change (Coordinated Universal Time).</summary>
public sealed record SitemapUrl(string Path, DateTime LastModifiedUtc);
