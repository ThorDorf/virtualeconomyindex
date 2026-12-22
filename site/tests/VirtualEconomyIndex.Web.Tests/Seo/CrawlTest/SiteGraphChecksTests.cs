using System.Net;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

/// <summary>The checks over a whole crawl, on a site of the home page and one item.</summary>
public sealed class SiteGraphChecksTests
{
    private const string SitemapFile = "/sitemaps/items.xml";

    [Fact]
    public void A_linked_and_listed_page_passes()
    {
        var crawl = CrawlOf(Item("/"));

        Assert.Empty(SiteGraphChecks.SitemapEntries(crawl));
        Assert.Empty(SiteGraphChecks.InternalLinks(crawl));
        Assert.Empty(SiteGraphChecks.Reachability(crawl));
    }

    [Fact]
    public void A_sitemap_entry_that_is_listed_twice_missing_unreleased_or_not_self_canonical_fails()
    {
        Assert.Single(SiteGraphChecks.SitemapEntries(CrawlOf(Item("/") with { SitemapFiles = [SitemapFile, SitemapFile] })));
        Assert.Single(SiteGraphChecks.SitemapEntries(CrawlOf(Item("/") with { StatusCode = HttpStatusCode.NotFound, Document = null })));
        Assert.Single(SiteGraphChecks.SitemapEntries(CrawlOf(Item("/") with { StoredState = IndexState.NoIndex })));

        var otherCanonical = CrawlPageFixture.Item(CrawlPageFixture.Html(CrawlPageFixture.VariantPath)) with { SitemapFiles = [SitemapFile] };
        Assert.Single(SiteGraphChecks.SitemapEntries(CrawlOf(otherCanonical)));
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Gone)]
    [InlineData(HttpStatusCode.MovedPermanently)]
    public void A_link_to_a_page_that_is_not_served_fails(HttpStatusCode statusCode)
    {
        var target = CrawlPageFixture.Page("/cs2/", null, statusCode, "/");

        var failure = Assert.Single(SiteGraphChecks.InternalLinks(CrawlOf(target)));

        Assert.Equal("/cs2/", failure.Path);
        Assert.Contains("linked from /", failure.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void A_link_to_a_hidden_page_fails()
    {
        Assert.Single(SiteGraphChecks.InternalLinks(CrawlOf(Item("/") with { StoredState = IndexState.Hidden })));
    }

    [Fact]
    public void An_indexable_page_that_only_an_unreachable_page_links_fails()
    {
        Assert.Single(SiteGraphChecks.Reachability(CrawlOf(Item("/orphan/"))));
        Assert.Empty(SiteGraphChecks.Reachability(CrawlOf(Item("/orphan/") with { StoredState = IndexState.NoIndex })));
    }

    private static CrawledPage Item(params string[] linkedFromPaths) =>
        CrawlPageFixture.Page(CrawlPageFixture.ItemPath, CrawlPageFixture.Html(CrawlPageFixture.ItemPath), linkedFromPaths: linkedFromPaths) with
        {
            SitemapFiles = [SitemapFile],
        };

    private static SiteCrawl CrawlOf(CrawledPage page) =>
        new([CrawlPageFixture.Page("/", CrawlPageFixture.Html("/")), page], TimeSpan.Zero, ReachedPageLimit: false);
}
