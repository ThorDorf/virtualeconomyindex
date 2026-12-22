using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Learn.Articles;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.QueryParameters;
using VirtualEconomyIndex.Web.Seo.Sitemaps;
using static VirtualEconomyIndex.Web.Tests.Pages.Learn.Articles.ArticleTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Learn.Articles;

public sealed class LearnHubModelTests
{
    [Fact]
    public async Task The_hub_lists_the_articles_with_their_reading_time()
    {
        var model = CreateModel(new FakeDocumentService([Article("a", "Article A")], [Summary("a", "Article A"), Summary("b", "Article B")]));

        Assert.IsType<PageResult>(await model.OnGetAsync(CancellationToken.None));

        Assert.Equal([("/learn/a/", 3), ("/learn/b/", null)], model.Articles.Select(article => (article.Path, article.ReadingTimeMinutes)));
        Assert.Equal("Learn: Counter-Strike 2 Trading Guides and Articles", model.Metadata.Title);
        Assert.InRange(model.Metadata.Description.Length, 120, 155);
        Assert.Equal("/learn/", model.Metadata.CanonicalPath);
        Assert.Equal(IndexState.Indexable, model.Metadata.IndexState);
        Assert.Equal(WebPageTypes.EditorialHub, model.ViewData[LayoutViewDataKeys.PageType]);
        Assert.Equal(["content"], model.Metadata.CacheTags);
    }

    [Fact]
    public async Task The_second_page_holds_the_rest_and_a_page_beyond_the_last_is_not_found()
    {
        var service = new FakeDocumentService([], [Summary("a", "Article A"), Summary("b", "Article B"), Summary("c", "Article C")], pageSize: 1);
        var second = CreateModel(service, "?page=2");

        await second.OnGetAsync(CancellationToken.None);

        Assert.Equal(["/learn/c/"], second.Articles.Select(article => article.Path));
        Assert.Equal("/learn/?page=2", second.Metadata.CanonicalPath);
        Assert.Contains("Page 2", second.Metadata.Title, StringComparison.Ordinal);
        Assert.IsType<NotFoundResult>(await CreateModel(service, "?page=3").OnGetAsync(CancellationToken.None));
        Assert.IsType<NotFoundResult>(await CreateModel(service, "?page=zero").OnGetAsync(CancellationToken.None));
    }

    [Fact]
    public async Task A_hub_without_articles_is_still_a_page()
    {
        var model = CreateModel(new FakeDocumentService([], []));

        Assert.IsType<PageResult>(await model.OnGetAsync(CancellationToken.None));
        Assert.Empty(model.Articles);
    }

    [Fact]
    public async Task The_navigation_has_learn_in_the_header_and_articles_in_the_footer()
    {
        var entries = await new LearnNavigationEntryProvider().GetEntriesAsync(CancellationToken.None);

        Assert.Equal(
            [(NavigationArea.Header, "Learn", "/learn/", null), (NavigationArea.Footer, "Articles", "/learn/", "/learn/")],
            entries.Select(entry => (entry.Area, Localizer<LearnNavigationEntryProvider>()[entry.LabelResourceKey].Value, entry.Path, entry.ParentPath)));
        Assert.Equal(60, entries[0].Order);
    }

    [Fact]
    public async Task The_sitemap_lists_the_hub_only_when_an_article_is_published()
    {
        Assert.Empty(await ReadSitemapAsync(new FakeDocumentService([], [])));
        Assert.Equal(
            [new SitemapUrl("/learn/", new DateTime(2027, 1, 5, 0, 0, 0, DateTimeKind.Utc))],
            await ReadSitemapAsync(new FakeDocumentService([], [Summary("a", "Article A", updatedOn: new DateOnly(2027, 1, 5))])));
    }

    private static async Task<List<SitemapUrl>> ReadSitemapAsync(FakeDocumentService service)
    {
        var urls = new List<SitemapUrl>();
        await foreach (var url in new LearnSitemapPathSource(service, NullLogger<LearnSitemapPathSource>.Instance).GetUrlsAsync(CancellationToken.None))
        {
            urls.Add(url);
        }

        return urls;
    }

    private static LearnHubModel CreateModel(FakeDocumentService service, string queryString = "") =>
        new(
            service,
            PatternBuilder,
            new CanonicalPathBuilder(),
            new FakeWebPageNodeBuilder(),
            Options.Create(new LearnOptions { HubPageSize = 2 }),
            Localizer<LearnHubModel>())
        {
            PageContext = PageContext(queryString),
        };
}
