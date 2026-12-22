namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

/// <summary>The result of one crawl of the whole site.</summary>
/// <param name="Pages">Every address asked for, ordered by path.</param>
/// <param name="Duration">The time the crawl took, without the start of the host.</param>
/// <param name="ReachedPageLimit">Whether addresses were left out because of <see cref="SiteCrawler.MaximumPageCount"/>.</param>
public sealed record SiteCrawl(IReadOnlyList<CrawledPage> Pages, TimeSpan Duration, bool ReachedPageLimit)
{
    /// <summary>The pages that answered 200 with HTML.</summary>
    public IEnumerable<CrawledPage> HtmlPages => Pages.Where(page => page.Document is not null);
}
