using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Patterns;

namespace VirtualEconomyIndex.Web.Pages.EditorialSupport;

/// <summary>
/// The base class of every page whose text is a content file: <see cref="LoadDocumentAsync"/> loads the document for a URL
/// path and fills <see cref="PublicPageModel.Metadata"/> from its front matter.
/// </summary>
public abstract class EditorialPageModel : PublicPageModel
{
    private const string AuthorPathPrefix = "/authors/";
    private const string ArticleOpenGraphType = "article";

    /// <summary>The content types whose <c>og:type</c> is <c>article</c> (playbook section 3.7): articles, statistics and release pages.</summary>
    private static readonly HashSet<ContentFileType> ArticleTypes =
    [
        ContentFileType.Article,
        ContentFileType.Guide,
        ContentFileType.Statistics,
        ContentFileType.Update,
    ];

    private readonly IContentDocumentService contentDocumentService;
    private readonly IPagePatternBuilder pagePatternBuilder;
    private ContentDocument? document;

    protected EditorialPageModel(IContentDocumentService contentDocumentService, IPagePatternBuilder pagePatternBuilder)
    {
        ArgumentNullException.ThrowIfNull(contentDocumentService);
        ArgumentNullException.ThrowIfNull(pagePatternBuilder);

        this.contentDocumentService = contentDocumentService;
        this.pagePatternBuilder = pagePatternBuilder;
    }

    /// <summary>The loaded document; set when <see cref="LoadDocumentAsync"/> returns <c>null</c>.</summary>
    public ContentDocument Document =>
        document ?? throw new InvalidOperationException("LoadDocumentAsync has not loaded a document.");

    /// <summary>
    /// Loads the document served at <paramref name="urlPath"/>. Always adds the cache tag <c>content</c>, also to a 404. Returns <c>NotFound()</c> when there is none,
    /// and otherwise <c>null</c> after setting the title (front matter <c>title</c> with the brand suffix rule), description,
    /// canonical path, index state (<see cref="IndexState.Indexable"/>, or <see cref="IndexState.NoIndex"/> for a draft shown
    /// because <see cref="ContentOptions.ShowDrafts"/> is on), the content modified time and
    /// the Open Graph dates and author path.
    /// </summary>
    protected async Task<IActionResult?> LoadDocumentAsync(string urlPath, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(urlPath);

        // Tagged before the lookup, so that an output-cached 404 is evicted with the rest when the content import publishes
        // the page; otherwise a newly published page stays 404 for the whole Editorial cache duration.
        Metadata.CacheTags.Add(CacheTags.Content);
        var loaded = await contentDocumentService.GetByUrlPathAsync(urlPath, cancellationToken);
        if (loaded is null)
        {
            return NotFound();
        }

        document = loaded;
        var frontMatter = loaded.FrontMatter;

        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(frontMatter.Title);
        Metadata.Description = frontMatter.Description;
        Metadata.CanonicalPath = loaded.UrlPath;
        Metadata.IndexState = frontMatter.Status == ContentStatus.Draft ? IndexState.NoIndex : IndexState.Indexable;
        Metadata.ContentModifiedAtUtc = loaded.ModifiedAtUtc;

        if (ArticleTypes.Contains(frontMatter.Type))
        {
            Metadata.OpenGraph.Type = ArticleOpenGraphType;
        }

        Metadata.OpenGraph.PublishedAtUtc = frontMatter.Published?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        Metadata.OpenGraph.ModifiedAtUtc = loaded.ModifiedAtUtc;
        Metadata.OpenGraph.AuthorPath = string.IsNullOrEmpty(frontMatter.Author) ? null : AuthorPathPrefix + frontMatter.Author + "/";
        return null;
    }
}
