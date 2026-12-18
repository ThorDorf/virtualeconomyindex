namespace VirtualEconomyIndex.Data.Queries.Site;

/// <summary>The sitemap files that hold at least one <c>Indexable</c> page (SEO-5).</summary>
public interface ISitemapFilesQuery
{
    /// <summary>Returns the sitemap files in file name order. Never returns <c>null</c>; no files gives an empty list.</summary>
    Task<SitemapFilesReadModel> GetAsync(CancellationToken cancellationToken);
}
