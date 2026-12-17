namespace VirtualEconomyIndex.Web.Seo.Sitemaps;

/// <summary>One language alternate of a sitemap URL: the language tag (for example <c>de</c>) and the site-relative path.</summary>
public sealed record SitemapAlternate(string LanguageTag, string Path);
