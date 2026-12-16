namespace VirtualEconomyIndex.Web.Seo.Sitemaps;

/// <summary>One sitemap file of a section, with the time its newest URL changed (Coordinated Universal Time).</summary>
public sealed record SitemapFile(string FileName, DateTime LastModifiedUtc);
