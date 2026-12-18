namespace VirtualEconomyIndex.Data.Queries.Site;

/// <summary>The sitemap files of the site, ordered by file name.</summary>
public sealed record SitemapFilesReadModel(IReadOnlyList<SitemapFileReadModel> Files);
