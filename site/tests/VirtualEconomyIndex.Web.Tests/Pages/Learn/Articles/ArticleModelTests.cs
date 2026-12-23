using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.ArticleLayout;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Pages.Learn.Articles;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using static VirtualEconomyIndex.Web.Tests.Pages.Learn.Articles.ArticleTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Learn.Articles;

public sealed class ArticleModelTests
{
    [Fact]
    public async Task A_draft_and_an_unknown_article_are_not_found()
    {
        var model = CreateModel(new FakeDocumentService([Article("float", "Float", ContentStatus.Draft)], []));

        Assert.IsType<NotFoundResult>(await model.OnGetAsync("float", CancellationToken.None));
        Assert.IsType<NotFoundResult>(await model.OnGetAsync("no-such-article", CancellationToken.None));
    }

    [Fact]
    public async Task An_article_fills_the_layout_the_metadata_and_the_structured_data()
    {
        var nodeBuilder = new FakeArticleNodeBuilder();
        var model = CreateModel(new FakeDocumentService([Article("float", "Float"), Author("editorial-team", "Editorial team")], []), nodeBuilder);

        Assert.IsType<PageResult>(await model.OnGetAsync("float", CancellationToken.None));

        Assert.Equal("/learn/float/", model.Metadata.CanonicalPath);
        Assert.Equal("article", model.Metadata.OpenGraph.Type);
        Assert.Equal("/authors/editorial-team/", model.Metadata.OpenGraph.AuthorPath);
        Assert.Equal(WebPageTypes.Article, model.ViewData[LayoutViewDataKeys.PageType]);
        Assert.Equal([("Home", "/"), ("Learn", "/learn/"), ("Float", null)], model.Metadata.Breadcrumb.Select(entry => (entry.Text, entry.Path)));

        var layout = Assert.IsType<ArticleLayoutModel>(model.ViewData[ArticleLayoutModel.ViewDataKey]);
        Assert.Equal("Editorial team", layout.AuthorName);
        Assert.Equal("Float", layout.Stage!.Name);
        Assert.Equal("The description of the article.", layout.Stage.Lead);
        Assert.Equal([new ArticleHeading("One", "one")], layout.Headings);
        Assert.Equal(new DateTimeOffset(2026, 12, 20, 0, 0, 0, TimeSpan.Zero), layout.UpdatedOn);
        Assert.Equal("3 minute read", model.ReadingTimeText);
        Assert.Equal(2, model.BodyView.InContentSlotCount);
        Assert.Equal(new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Utc), nodeBuilder.Facts!.PublishedAtUtc);
        Assert.Null(nodeBuilder.Facts.AuthorName);
        Assert.Null(nodeBuilder.Facts.AuthorPath);
    }

    [Fact]
    public async Task A_short_article_has_no_list_of_its_contents()
    {
        var service = new FakeDocumentService([Article("float", "Float")], []);
        var wordCount = (await service.GetByUrlPathAsync("/learn/float/", CancellationToken.None))!.Body.WordCount;
        var model = CreateModel(service, contentsMinimumWords: wordCount + 1);

        await model.OnGetAsync("float", CancellationToken.None);

        Assert.Empty(model.LayoutData.Headings);
    }

    [Fact]
    public async Task A_named_author_is_a_person_in_the_structured_data()
    {
        var document = Article("float", "Float");
        document = document with { FrontMatter = document.FrontMatter with { Author = "founder" } };
        var nodeBuilder = new FakeArticleNodeBuilder();
        var model = CreateModel(new FakeDocumentService([document, Author("founder", "Founder Name")], []), nodeBuilder);

        await model.OnGetAsync("float", CancellationToken.None);

        Assert.Equal("Founder Name", nodeBuilder.Facts!.AuthorName);
        Assert.Equal("/authors/founder/", nodeBuilder.Facts.AuthorPath);
    }

    [Fact]
    public async Task An_unchanged_article_shows_no_update_date()
    {
        var document = Article("float", "Float");
        document = document with { FrontMatter = document.FrontMatter with { Updated = document.FrontMatter.Published } };
        var model = CreateModel(new FakeDocumentService([document], []));

        await model.OnGetAsync("float", CancellationToken.None);

        Assert.Null(model.LayoutData.UpdatedOn);
    }

    [Fact]
    public async Task Related_articles_are_never_about_another_game()
    {
        ContentSummary[] summaries = [Summary("whip", "Abyssal whip", gameSlug: "osrs"), Summary("general", "General", gameSlug: null), Summary("a", "Article A")];
        var model = CreateModel(new FakeDocumentService([Article("float", "Float")], summaries));

        await model.OnGetAsync("float", CancellationToken.None);

        Assert.Equal(["/learn/a/", "/learn/general/"], model.NextArticles.Select(article => article.Content.Url));
    }

    [Fact]
    public async Task Related_articles_leave_out_the_article_itself_and_games_that_are_not_open_and_put_the_same_game_first()
    {
        ContentSummary[] summaries = [Summary("float", "Float"), Summary("charizard", "Charizard", gameSlug: "not-open"), Summary("general", "General", gameSlug: null), Summary("a", "Article A"), Summary("b", "Article B"), Summary("c", "Article C")];
        var model = CreateModel(new FakeDocumentService([Article("float", "Float")], summaries, pageSize: 2));

        await model.OnGetAsync("float", CancellationToken.None);

        Assert.Equal(["/learn/a/", "/learn/b/", "/learn/c/"], model.NextArticles.Select(article => article.Content.Url));
    }

    [Fact]
    public async Task A_tool_that_is_not_registered_is_not_linked()
    {
        var document = Article("float", "Float");
        document = document with { FrontMatter = document.FrontMatter with { RelatedTools = ["float-ranges"] } };
        var model = CreateModel(new FakeDocumentService([document], []));

        await model.OnGetAsync("float", CancellationToken.None);

        Assert.Empty(model.LayoutData.Related);
    }

    [Theory]
    [InlineData(true, true, "Reviewer Name")]
    [InlineData(true, false, null)]
    [InlineData(false, true, null)]
    public async Task The_reviewer_is_named_only_for_a_machine_assisted_text_with_a_recorded_review(bool machineAssisted, bool isReviewed, string? expected)
    {
        var document = Article("float", "Float");
        document = document with
        {
            FrontMatter = document.FrontMatter with
            {
                MachineAssisted = machineAssisted,
                Reviewer = "reviewer",
                Reviewed = isReviewed ? new DateOnly(2026, 12, 19) : null,
            },
        };
        var model = CreateModel(new FakeDocumentService([document, Author("reviewer", "Reviewer Name")], []));

        await model.OnGetAsync("float", CancellationToken.None);

        Assert.Equal(expected, model.ReviewerName);
        Assert.Equal(expected is not null, model.ReviewedOn is not null);
    }

    [Theory]
    [InlineData(ContentDisclosure.Affiliate, true)]
    [InlineData(ContentDisclosure.None, false)]
    public async Task Only_an_affiliate_article_shows_the_disclosure(ContentDisclosure disclosure, bool expected)
    {
        var document = Article("float", "Float");
        document = document with { FrontMatter = document.FrontMatter with { Disclosure = disclosure } };
        var model = CreateModel(new FakeDocumentService([document], []));

        await model.OnGetAsync("float", CancellationToken.None);

        Assert.Equal(expected, model.ShowsAffiliateDisclosure);
    }

    private static ArticleModel CreateModel(FakeDocumentService service, FakeArticleNodeBuilder? nodeBuilder = null, int contentsMinimumWords = 0) =>
        new(
            service,
            PatternBuilder,
            nodeBuilder ?? new FakeArticleNodeBuilder(),
            LinkModuleBuilder(),
            new ToolCatalogue([]),
            new FakeShowcaseBuilder(),
            ReleasedGames,
            LocalizerFactory,
            Options.Create(new LearnOptions { ContentsMinimumWords = contentsMinimumWords }),
            Localizer<ArticleModel>())
        {
            PageContext = PageContext(),
        };
}
