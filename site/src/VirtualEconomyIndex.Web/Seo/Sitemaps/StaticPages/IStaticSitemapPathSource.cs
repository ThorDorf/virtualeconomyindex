namespace VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

/// <summary>
/// Supplies the hand-made pages (home, hubs, company and legal pages) that belong in the <c>static</c> sitemap section.
/// Page areas implement it in their own folder and register it as a scoped service from their module.
/// </summary>
public interface IStaticSitemapPathSource
{
    IAsyncEnumerable<SitemapUrl> GetUrlsAsync(CancellationToken cancellationToken);
}
