namespace VirtualEconomyIndex.Web.Seo.Sitemaps;

/// <summary>
/// Supplies the language alternates of a sitemap URL (playbook section 4.12). No implementation exists until
/// SEO-030; the writer treats "no provider registered" as "no alternates".
/// </summary>
public interface ISitemapAlternateProvider
{
    IReadOnlyList<SitemapAlternate> GetAlternates(string path);
}
