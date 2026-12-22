using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.Markdown;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.QueryParameters;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Learn.Articles;

/// <summary><c>/learn/</c>: every published article and guide, newest first (task WEB-041 step 4).</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Editorial)]
public sealed class LearnHubModel(
    IContentDocumentService contentDocumentService,
    IPagePatternBuilder pagePatternBuilder,
    ICanonicalPathBuilder canonicalPathBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IOptions<LearnOptions> options,
    IStringLocalizer<LearnHubModel> text) : PublicPageModel
{
    /// <summary>The articles of the requested page; empty when nothing is published.</summary>
    public IReadOnlyList<LearnHubEntry> Articles { get; private set; } = [];

    /// <summary>The page being shown and the number of pages.</summary>
    public PaginationWindow Pagination { get; private set; } = null!;

    /// <summary>The number of articles on one page, from the options.</summary>
    public int PageSize => options.Value.HubPageSize;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!PageNumberParser.TryParse(Request.Query, out var pageNumber))
        {
            return NotFound();
        }

        var articles = await ArticleList.ReadAllAsync(contentDocumentService, cancellationToken);
        var pagination = PaginationWindow.Create(pageNumber, articles.Count, PageSize);
        if (pagination is null)
        {
            return NotFound();
        }

        Pagination = pagination;
        var entries = new List<LearnHubEntry>();
        foreach (var article in articles.Skip((pageNumber - 1) * PageSize).Take(PageSize))
        {
            entries.Add(await BuildEntryAsync(article, cancellationToken));
        }

        Articles = entries;

        this.SetPageType(WebPageTypes.EditorialHub);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["Title"].Value, pageNumber);
        Metadata.Description = text["Description"].Value;
        Metadata.CanonicalPath = canonicalPathBuilder.Build(LearnPaths.Hub, Request.Query);
        Metadata.IndexState = IndexState.Indexable;
        Metadata.CacheTags.Add(CacheTags.Content);
        if (articles.Count > 0)
        {
            Metadata.ContentModifiedAtUtc = articles.Max(article => article.UpdatedOn).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        }

        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text["Heading"].Value, null),
        ];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
        return Page();
    }

    /// <summary>The stored list has no word count, so the reading time comes from the parsed file, which the content service caches.</summary>
    private async Task<LearnHubEntry> BuildEntryAsync(ContentSummary article, CancellationToken cancellationToken)
    {
        var document = await contentDocumentService.GetByUrlPathAsync(article.UrlPath, cancellationToken);
        var date = article.PublishedOn ?? article.UpdatedOn;
        return new LearnHubEntry(
            article.Title,
            article.Description,
            article.UrlPath,
            new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
            document is null ? null : ReadingTime.Minutes(document.Body.WordCount));
    }
}
