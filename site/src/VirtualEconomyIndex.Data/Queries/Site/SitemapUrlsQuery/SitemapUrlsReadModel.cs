namespace VirtualEconomyIndex.Data.Queries.Site;

/// <summary>One sitemap file: its name and its URLs in path order.</summary>
public sealed record SitemapUrlsReadModel(string FileName, IReadOnlyList<SitemapUrlReadModel> Urls);
