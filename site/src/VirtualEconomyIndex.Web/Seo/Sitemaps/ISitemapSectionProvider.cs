namespace VirtualEconomyIndex.Web.Seo.Sitemaps;

/// <summary>
/// One section of the XML sitemaps: <c>/sitemap.xml</c> lists every file of every provider and
/// <c>/sitemaps/{fileName}.xml</c> streams the URLs of one file (architecture section 2.3).
/// Register implementations as scoped services from the feature's own module. Never add to a central list.
/// </summary>
public interface ISitemapSectionProvider
{
    string SectionName { get; }

    Task<IReadOnlyList<SitemapFile>> GetFilesAsync(CancellationToken cancellationToken);

    IAsyncEnumerable<SitemapUrl> GetUrlsAsync(string fileName, CancellationToken cancellationToken);
}
