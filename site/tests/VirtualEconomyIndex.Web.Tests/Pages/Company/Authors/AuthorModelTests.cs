using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.Company.Authors;
using VirtualEconomyIndex.Web.Tests.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Tests.Pages.Learn.Articles;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.ProfilePage;

namespace VirtualEconomyIndex.Web.Tests.Pages.Company.Authors;

public sealed class AuthorModelTests
{
    private const string AuthorSlug = "editorial-team";
    private const string AuthorPath = "/authors/editorial-team/";

    [Fact]
    public async Task An_unknown_author_is_not_found()
    {
        var model = CreateModel(new FakeContentDocumentService(document: null));

        var result = await model.OnGetAsync("nobody", CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task A_file_of_another_type_under_the_author_path_is_not_found()
    {
        var model = CreateModel(new FakeContentDocumentService(Document(ContentFileType.Article, ContentStatus.Published)));

        var result = await model.OnGetAsync(AuthorSlug, CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task A_published_author_is_indexable_with_the_name_as_title_h1_and_breadcrumb()
    {
        var model = CreateModel(new FakeContentDocumentService(Document(ContentFileType.Author, ContentStatus.Published)));

        var result = await model.OnGetAsync(AuthorSlug, CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal("Editorial Team", model.Name);
        Assert.Equal("Editorial Team | Finished", model.Metadata.Title);
        Assert.Equal("A description of the author.", model.Metadata.Description);
        Assert.Equal(AuthorPath, model.Metadata.CanonicalPath);
        Assert.Equal(IndexState.Indexable, model.Metadata.IndexState);
        Assert.Equal(["content"], model.Metadata.CacheTags);
        Assert.Equal(
            [("Home", "/"), ("About", "/about/"), ("Editorial Team", (string?)null)],
            model.Metadata.Breadcrumb.Select(entry => (entry.Text, entry.Path)));
        Assert.Equal(
            ["Home", "About", "Editorial Team"],
            model.BreadcrumbTrail.Select(item => item.Text));
        Assert.Null(model.BreadcrumbTrail[^1].Url);
    }

    [Fact]
    public async Task A_draft_author_shown_by_configuration_is_noindex()
    {
        var model = CreateModel(new FakeContentDocumentService(Document(ContentFileType.Author, ContentStatus.Draft)));

        await model.OnGetAsync(AuthorSlug, CancellationToken.None);

        Assert.Equal(IndexState.NoIndex, model.Metadata.IndexState);
    }

    [Fact]
    public async Task The_structured_data_is_the_profile_page_nodes_built_with_no_job_title_and_no_same_as()
    {
        var builder = new RecordingProfilePageNodeBuilder();
        var model = CreateModel(new FakeContentDocumentService(Document(ContentFileType.Author, ContentStatus.Published)), builder);

        await model.OnGetAsync(AuthorSlug, CancellationToken.None);

        Assert.Equal(1, builder.CallCount);
        Assert.Equal("Editorial Team", builder.Name);
        Assert.Null(builder.JobTitle);
        Assert.Empty(builder.SameAsUrls);
        Assert.Equal(AuthorPath, builder.Metadata?.CanonicalPath);
        Assert.Equal(["ProfilePage", "Person"], model.Metadata.StructuredData.Select(node => node["@type"]!.GetValue<string>()));
    }

    [Fact]
    public async Task The_articles_of_this_author_are_listed_and_the_others_are_left_out()
    {
        var articles = new List<ContentSummary>
        {
            Summary("Pricing basics", "/learn/pricing-basics/", AuthorSlug),
            Summary("Someone else's article", "/learn/other/", "founder"),
            Summary("Fees explained", "/learn/fees/", AuthorSlug),
            Summary("No author", "/learn/no-author/", null),
        };
        var model = CreateModel(new FakeContentDocumentService(Document(ContentFileType.Author, ContentStatus.Published), articles));

        await model.OnGetAsync(AuthorSlug, CancellationToken.None);

        Assert.Equal(["Pricing basics", "Fees explained"], model.ArticleLinks.Select(article => article.Text));
        Assert.Equal("Articles by Editorial Team", model.ArticlesHeading);
    }

    [Fact]
    public async Task An_author_without_articles_has_no_article_list()
    {
        var model = CreateModel(new FakeContentDocumentService(Document(ContentFileType.Author, ContentStatus.Published), []));

        await model.OnGetAsync(AuthorSlug, CancellationToken.None);

        Assert.Empty(model.ArticleLinks);
    }

    [Fact]
    public async Task The_body_is_rendered_with_no_in_content_slot()
    {
        var model = CreateModel(new FakeContentDocumentService(Document(ContentFileType.Author, ContentStatus.Published)));

        await model.OnGetAsync(AuthorSlug, CancellationToken.None);

        Assert.Equal(0, model.BodyView.InContentSlotCount);
        Assert.Empty(model.BodyView.InContentSlotSegmentIndexes);
    }

    [Fact]
    public async Task No_article_is_listed_while_the_article_pages_are_not_served()
    {
        var service = new FakeContentDocumentService(Document(ContentFileType.Author, ContentStatus.Published), [Summary("One", "/learn/one/", AuthorSlug)]);
        var model = CreateModel(service, articlesServed: false);

        await model.OnGetAsync(AuthorSlug, CancellationToken.None);

        Assert.Empty(model.ArticleLinks);
    }

    private static AuthorModel CreateModel(IContentDocumentService service, IProfilePageNodeBuilder? profilePageNodeBuilder = null, bool articlesServed = true) =>
        new(service, new SuffixPatternBuilder(), profilePageNodeBuilder ?? new RecordingProfilePageNodeBuilder(), new FakeNavigationService(articlesServed ? [new FakeArticleHubNavigationEntryProvider()] : []), ArticleTestSupport.ReleasedGames, new ArticleTestSupport.FakeShowcaseBuilder(), new FakeLocalizer());

    private static ContentSummary Summary(string title, string urlPath, string? authorSlug) =>
        new(title, "A description.", urlPath, authorSlug, null, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 2));

    private static ContentDocument Document(ContentFileType type, ContentStatus status)
    {
        var frontMatter = new ContentFrontMatter
        {
            Title = "Editorial Team",
            Description = "A description of the author.",
            Slug = AuthorSlug,
            Type = type,
            Status = status,
            Published = new DateOnly(2026, 12, 18),
        };
        var body = new ContentBody([new HtmlContentSegment(new HtmlString("<p>The team writes the texts.</p>"), true)], [], 5, []);
        return new ContentDocument(frontMatter, body, AuthorPath, new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Utc));
    }

    private sealed class FakeContentDocumentService(ContentDocument? document, IReadOnlyList<ContentSummary>? articles = null) : IContentDocumentService
    {
        public Task<ContentDocument?> GetByUrlPathAsync(string urlPath, CancellationToken cancellationToken) =>
            Task.FromResult(document is not null && document.UrlPath == urlPath ? document : null);

        public Task<IReadOnlyList<ContentSummary>> ListAsync(ContentType contentType, int pageNumber, CancellationToken cancellationToken)
        {
            Assert.Equal(ContentType.Article, contentType);
            Assert.Equal(1, pageNumber);
            return Task.FromResult(articles ?? []);
        }
    }

    private sealed class RecordingProfilePageNodeBuilder : IProfilePageNodeBuilder
    {
        public int CallCount { get; private set; }

        public PageMetadata? Metadata { get; private set; }

        public string? Name { get; private set; }

        public string? JobTitle { get; private set; }

        public IReadOnlyList<string> SameAsUrls { get; private set; } = [];

        public IReadOnlyList<JsonObject> Build(PageMetadata metadata, string name, string? jobTitle, IReadOnlyList<string> sameAsUrls)
        {
            CallCount++;
            Metadata = metadata;
            Name = name;
            JobTitle = jobTitle;
            SameAsUrls = sameAsUrls;
            return [new JsonObject { ["@type"] = "ProfilePage" }, new JsonObject { ["@type"] = "Person" }];
        }
    }

    private sealed class SuffixPatternBuilder : IPagePatternBuilder
    {
        public string BuildTitle(PagePatternType type, IReadOnlyDictionary<string, string> values, int pageNumber = 1) =>
            throw new NotSupportedException();

        public string FinishHandWrittenTitle(string title, int pageNumber = 1) => title + " | Finished";

        public string BuildDescription(PagePatternType type, IReadOnlyDictionary<string, string> values) =>
            throw new NotSupportedException();

        public string BuildHeading(PagePatternType type, IReadOnlyDictionary<string, string> values) =>
            throw new NotSupportedException();
    }

    /// <summary>The texts of <c>AuthorModel.resx</c>, read by key; a missing key is its own name.</summary>
    private sealed class FakeLocalizer : IStringLocalizer<AuthorModel>
    {
        private static readonly Dictionary<string, string> Texts = new(StringComparer.Ordinal)
        {
            ["BreadcrumbHome"] = "Home",
            ["BreadcrumbAbout"] = "About",
            ["ArticlesHeading"] = "Articles by {0}",
        };

        public LocalizedString this[string name] => new(name, Value(name));

        public LocalizedString this[string name, params object[] arguments] =>
            new(name, string.Format(CultureInfo.InvariantCulture, Value(name), arguments));

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];

        private static string Value(string name) => Texts.TryGetValue(name, out var value) ? value : name;
    }
}
