namespace VirtualEconomyIndex.Data.Queries.Site;

/// <summary>The URLs of one sitemap file that hold <c>Indexable</c> pages (SEO-5).</summary>
public interface ISitemapUrlsQuery
{
    /// <summary>
    /// Returns the URLs of the sitemap file <paramref name="fileName"/> in path order, or <c>null</c> when no
    /// <c>Indexable</c> page has that file name.
    /// </summary>
    Task<SitemapUrlsReadModel?> GetAsync(string fileName, CancellationToken cancellationToken);
}
