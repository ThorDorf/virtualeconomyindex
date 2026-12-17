namespace VirtualEconomyIndex.Web.Seo.Sitemaps;

/// <summary>A sitemap file together with the provider that serves it.</summary>
public sealed record SitemapSectionFile(ISitemapSectionProvider Provider, SitemapFile File);
