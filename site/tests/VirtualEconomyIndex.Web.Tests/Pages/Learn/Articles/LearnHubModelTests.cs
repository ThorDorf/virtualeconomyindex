using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging.Abstractions;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.Learn.Articles;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;
using static VirtualEconomyIndex.Web.Tests.Pages.Learn.Articles.ArticleTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Learn.Articles;

public sealed class LearnHubModelTests
{
    [Fact]
    public async Task The_hub_lists_the_articles()
    {
        var model = CreateModel(new FakeDocumentService([], [Summary("a", "Article A"), Summary("b", "Article B")]));

        Assert.IsType<PageResult>(await model.OnGetAsync(CancellationToken.None));

        Assert.Equal(["/learn/a/", "/learn/b/"], Assert.Single(model.Groups).Entries.Select(article => article.Content.Url));
        Assert.Equal("Learn: How Prices of Game Items Work - Virtual Economy Index", model.Metadata.Title);
        Assert.InRange(model.Metadata.Description.Length, 120, 155);
        Assert.Equal("/learn/", model.Metadata.CanonicalPath);
        Assert.Equal(IndexState.Indexable, model.Metadata.IndexState);
        Assert.Equal(WebPageTypes.EditorialHub, model.ViewData[LayoutViewDataKeys.PageType]);
        Assert.Equal(["content"], model.Metadata.CacheTags);
    }

    [Fact]
    public async Task The_articles_stand_under_their_game_and_those_of_a_game_that_is_not_open_are_left_out()
    {
        ContentSummary[] summaries = [Summary("a", "A", gameSlug: null), Summary("b", "B", "osrs"), Summary("c", "C"), Summary("d", "D", "not-open"), Summary("e", "E")];
        var model = CreateModel(new FakeDocumentService([], summaries, pageSize: 2));

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(["game-cs2", "game-osrs", "game-all"], model.Groups.Select(group => group.Identifier));
        Assert.Equal(["/learn/c/", "/learn/e/"], model.Groups[0].Entries.Select(tile => tile.Content.Url));
        Assert.Equal(["#game-cs2", "#game-osrs", "#game-all"], model.Stage.Choices!.Select(choice => choice.Url));
    }

    [Theory]
    [InlineData("?page=2")]
    [InlineData("?page=zero")]
    public async Task The_hub_is_one_page(string queryString)
    {
        var model = CreateModel(new FakeDocumentService([], [Summary("a", "Article A")]), queryString);

        Assert.IsType<NotFoundResult>(await model.OnGetAsync(CancellationToken.None));
        Assert.Equal(["content"], model.Metadata.CacheTags);
    }

    [Fact]
    public async Task A_hub_without_articles_is_still_a_page()
    {
        var model = CreateModel(new FakeDocumentService([], []));

        Assert.IsType<PageResult>(await model.OnGetAsync(CancellationToken.None));
        Assert.Empty(model.Groups);
        Assert.Null(model.Stage.ActionUrl);
    }

    [Fact]
    public async Task The_stage_leads_to_the_newest_article_about_an_open_game()
    {
        var model = CreateModel(new FakeDocumentService([Article("x", "Article X"), Article("a", "Article A"), Article("b", "Article B")], [Summary("x", "Article X", "not-open"), Summary("a", "Article A"), Summary("b", "Article B")]));

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal("Learn", model.Stage.Name);
        Assert.Equal("/learn/a/", model.Stage.ActionUrl);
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
            new FakeWebPageNodeBuilder(),
            new FakeShowcaseBuilder(),
            ReleasedGames,
            Localizer<LearnHubModel>())
        {
            PageContext = PageContext(queryString),
        };
}
