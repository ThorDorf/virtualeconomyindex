using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Features.Content.Markdown;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Hosting;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.LinkModules;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Article;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;
using VirtualEconomyIndex.Web.Tests.Pages.Home.Shell;

namespace VirtualEconomyIndex.Web.Tests.Pages.Learn.Articles;

/// <summary>Fakes and builders shared by the learn page tests; the pattern builder, link module builder and localisers are the real ones.</summary>
internal static class ArticleTestSupport
{
    public static readonly ServiceProvider Services = new ServiceCollection()
        .AddLogging()
        .AddLocalization(options => options.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath)
        .AddSingleton<IPagePatternBuilder, PagePatternBuilder>()
        .BuildServiceProvider();

    public static IPagePatternBuilder PatternBuilder => Services.GetRequiredService<IPagePatternBuilder>();

    public static IStringLocalizerFactory LocalizerFactory => Services.GetRequiredService<IStringLocalizerFactory>();

    public static IStringLocalizer<T> Localizer<T>() => Services.GetRequiredService<IStringLocalizer<T>>();

    public static ILinkModuleBuilder LinkModuleBuilder()
    {
        var options = Options.Create(new LinkModuleOptions
        {
            MinimumCandidates = 2,
            Maximums = new Dictionary<string, int>(StringComparer.Ordinal) { ["Article:RelatedArticles"] = 3 },
        });
        return new LinkModuleBuilder(options, new AnchorTextRules(options), NullLogger<LinkModuleBuilder>.Instance);
    }

    public static ContentDocument Article(string slug, string title, ContentStatus status = ContentStatus.Published, int wordCount = 450) =>
        new(
            new ContentFrontMatter
            {
                Title = title,
                Slug = slug,
                Description = "The description of the article.",
                Type = ContentFileType.Article,
                Status = status,
                Game = ContentGame.Cs2,
                Author = "editorial-team",
                Published = new DateOnly(2026, 12, 18),
                Updated = new DateOnly(2026, 12, 20),
                Takeaways = ["First.", "Second.", "Third."],
            },
            new ContentBody(
                [new HtmlContentSegment(new HtmlString("<h2 id=\"one\">One</h2>"), false), new HtmlContentSegment(new HtmlString("<p>Text.</p>"), true)],
                [new ContentHeading("One", "one", 2)],
                wordCount,
                []),
            "/learn/" + slug + "/",
            new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc));

    /// <summary>Two released games, Counter-Strike 2 first.</summary>
    public static IGameListQuery ReleasedGames { get; } = new FakeGameListQuery(new GameListEntryReadModel(1, "cs2", "Counter-Strike 2", "CS2", 10), new GameListEntryReadModel(2, "osrs", "Old School RuneScape", "OSRS", 10));

    public static ContentDocument Author(string slug, string name) =>
        new(
            new ContentFrontMatter { Title = name, Slug = slug, Description = "Writes the texts.", Type = ContentFileType.Author, Status = ContentStatus.Published },
            new ContentBody([], [], 0, []),
            "/authors/" + slug + "/",
            new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Utc));

    public static ContentSummary Summary(string slug, string title, string? gameSlug = "cs2", DateOnly? updatedOn = null) =>
        new(title, "About " + title + ".", "/learn/" + slug + "/", "editorial-team", gameSlug, new DateOnly(2026, 12, 18), updatedOn ?? new DateOnly(2026, 12, 19));

    public static PageContext PageContext(string queryString = "")
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.QueryString = new QueryString(queryString);
        return new PageContext
        {
            HttpContext = httpContext,
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
        };
    }

    public sealed class FakeDocumentService(IReadOnlyList<ContentDocument> documents, IReadOnlyList<ContentSummary> summaries, int pageSize = 50) : IContentDocumentService
    {
        public Task<ContentDocument?> GetByUrlPathAsync(string urlPath, CancellationToken cancellationToken) =>
            Task.FromResult(documents.FirstOrDefault(document => document.UrlPath == urlPath && document.FrontMatter.Status == ContentStatus.Published));

        public Task<IReadOnlyList<ContentSummary>> ListAsync(ContentType contentType, int pageNumber, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ContentSummary>>(contentType == ContentType.Article
                ? summaries.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList()
                : []);
    }

    /// <summary>Tiles for the paths it is given, and the given showcase for every document.</summary>
    public sealed class FakeShowcaseBuilder(EditorialShowcase? showcase = null) : IEditorialShowcaseBuilder
    {
        public Task<EditorialShowcase> BuildAsync(ContentDocument document, CancellationToken cancellationToken) =>
            Task.FromResult(showcase ?? EditorialShowcase.Empty);

        public Task<EditorialPicture> BuildPictureAsync(ContentDocument document, CancellationToken cancellationToken) =>
            Task.FromResult(new EditorialPicture("picture-of" + document.UrlPath, 3));

        public Task<IReadOnlyList<ItemGridEntry>> BuildItemsAsync(ContentDocument document, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ItemGridEntry>>([]);

        public Task<IReadOnlyList<EditorialTile>> BuildTilesAsync(IEnumerable<string> urlPaths, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<EditorialTile>>([.. urlPaths.Select(urlPath => new EditorialTile(new ItemGraphTileContent("Title", urlPath), "Description."))]);
    }

    public sealed class FakeWebPageNodeBuilder : IWebPageNodeBuilder
    {
        public JsonObject Build(PageMetadata metadata, string? mainEntityIdentifier = null, string? description = null, string type = "WebPage") =>
            new() { ["@type"] = type, ["name"] = metadata.Title };
    }

    public sealed class FakeArticleNodeBuilder : IArticleNodeBuilder
    {
        public ArticleFacts? Facts { get; private set; }

        public JsonObject Build(ArticleFacts facts)
        {
            Facts = facts;
            return new JsonObject { ["@type"] = "Article" };
        }
    }
}
