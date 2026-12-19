using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.EditorialSupport;
using VirtualEconomyIndex.Web.Seo.Patterns;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.Documents;

public sealed class EditorialPageModelTests
{
    private const string UrlPath = "/learn/how-prices-work/";

    [Fact]
    public async Task A_missing_document_is_not_found()
    {
        var model = new SamplePageModel(new FakeDocumentService(null));

        var result = await model.LoadAsync(UrlPath);

        Assert.IsType<NotFoundResult>(result);
        Assert.Throws<InvalidOperationException>(() => model.Document);
    }

    [Fact]
    public async Task A_published_article_fills_the_metadata()
    {
        var document = Document(ContentFileType.Article, ContentStatus.Published, published: new DateOnly(2026, 1, 2), modified: new DateOnly(2026, 2, 3));
        var model = new SamplePageModel(new FakeDocumentService(document));

        var result = await model.LoadAsync(UrlPath);

        Assert.Null(result);
        Assert.Same(document, model.Document);
        Assert.Equal("How prices work | Finished", model.Metadata.Title);
        Assert.Equal("A description of the page.", model.Metadata.Description);
        Assert.Equal(UrlPath, model.Metadata.CanonicalPath);
        Assert.Equal(IndexState.Indexable, model.Metadata.IndexState);
        Assert.Equal(["content"], model.Metadata.CacheTags);
        Assert.Equal(new DateTime(2026, 2, 3, 0, 0, 0, DateTimeKind.Utc), model.Metadata.ContentModifiedAtUtc);
        Assert.Equal("article", model.Metadata.OpenGraph.Type);
        Assert.Equal(new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc), model.Metadata.OpenGraph.PublishedAtUtc);
        Assert.Equal(new DateTime(2026, 2, 3, 0, 0, 0, DateTimeKind.Utc), model.Metadata.OpenGraph.ModifiedAtUtc);
        Assert.Equal("/authors/thor/", model.Metadata.OpenGraph.AuthorPath);
    }

    [Fact]
    public async Task A_draft_shown_by_configuration_is_noindex()
    {
        var model = new SamplePageModel(new FakeDocumentService(Document(ContentFileType.Article, ContentStatus.Draft)));

        await model.LoadAsync(UrlPath);

        Assert.Equal(IndexState.NoIndex, model.Metadata.IndexState);
    }

    [Theory]
    [InlineData(ContentFileType.Article, "article")]
    [InlineData(ContentFileType.Guide, "article")]
    [InlineData(ContentFileType.Statistics, "article")]
    [InlineData(ContentFileType.Update, "article")]
    [InlineData(ContentFileType.Glossary, "website")]
    [InlineData(ContentFileType.Methodology, "website")]
    [InlineData(ContentFileType.Legal, "website")]
    public async Task The_open_graph_type_is_article_only_for_articles_statistics_and_release_pages(ContentFileType type, string expected)
    {
        var model = new SamplePageModel(new FakeDocumentService(Document(type, ContentStatus.Published)));

        await model.LoadAsync(UrlPath);

        Assert.Equal(expected, model.Metadata.OpenGraph.Type);
    }

    [Fact]
    public async Task A_document_without_author_or_publication_date_has_no_open_graph_author_or_published_time()
    {
        var model = new SamplePageModel(new FakeDocumentService(Document(ContentFileType.Glossary, ContentStatus.Published, author: null, published: null)));

        await model.LoadAsync(UrlPath);

        Assert.Null(model.Metadata.OpenGraph.AuthorPath);
        Assert.Null(model.Metadata.OpenGraph.PublishedAtUtc);
    }

    private static ContentDocument Document(
        ContentFileType type,
        ContentStatus status,
        string? author = "thor",
        DateOnly? published = null,
        DateOnly? modified = null)
    {
        var frontMatter = new ContentFrontMatter
        {
            Title = "How prices work",
            Description = "A description of the page.",
            Type = type,
            Status = status,
            Author = author,
            Published = published,
        };
        var body = new ContentBody([new HtmlContentSegment(new HtmlString("<p>Text.</p>"), true)], [], 1, []);
        var modifiedOn = modified ?? published ?? new DateOnly(2026, 3, 4);
        return new ContentDocument(frontMatter, body, UrlPath, modifiedOn.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
    }

    private sealed class SamplePageModel(IContentDocumentService service) : EditorialPageModel(service, new SuffixPatternBuilder())
    {
        public Task<IActionResult?> LoadAsync(string urlPath) => LoadDocumentAsync(urlPath, CancellationToken.None);
    }

    private sealed class FakeDocumentService(ContentDocument? document) : IContentDocumentService
    {
        public Task<ContentDocument?> GetByUrlPathAsync(string urlPath, CancellationToken cancellationToken) =>
            Task.FromResult(document is not null && document.UrlPath == urlPath ? document : null);

        public Task<IReadOnlyList<ContentSummary>> ListAsync(ContentType contentType, int pageNumber, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ContentSummary>>([]);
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
}
