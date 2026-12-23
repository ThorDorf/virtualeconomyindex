using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;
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
    IEditorialShowcaseBuilder showcaseBuilder,
    IOptions<LearnOptions> options,
    IStringLocalizer<LearnHubModel> text) : PublicPageModel
{
    /// <summary>The articles of the requested page; empty when nothing is published.</summary>
    public IReadOnlyList<EditorialTile> Articles { get; private set; } = [];

    /// <summary>The opening of the page, with the item of the newest article.</summary>
    public StageContent Stage { get; private set; } = null!;

    /// <summary>The page being shown and the number of pages.</summary>
    public PaginationWindow Pagination { get; private set; } = null!;

    /// <summary>The number of articles on one page, from the options.</summary>
    public int PageSize => options.Value.HubPageSize;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        // Tagged before any 404, so that a cached 404 of a page number is evicted when the content import adds articles.
        Metadata.CacheTags.Add(CacheTags.Content);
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
        Articles = await showcaseBuilder.BuildTilesAsync(articles.Skip((pageNumber - 1) * PageSize).Take(PageSize).Select(article => article.UrlPath), cancellationToken);

        this.SetPageType(WebPageTypes.EditorialHub);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["Title"].Value, pageNumber);
        Metadata.Description = text["Description"].Value;
        Metadata.CanonicalPath = canonicalPathBuilder.Build(LearnPaths.Hub, Request.Query);
        Metadata.IndexState = IndexState.Indexable;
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
        Stage = await BuildStageAsync(articles, cancellationToken);
        return Page();
    }

    private async Task<StageContent> BuildStageAsync(IReadOnlyList<ContentSummary> articles, CancellationToken cancellationToken)
    {
        IReadOnlyList<BreadcrumbItem> trail = [.. Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path))];
        var newest = articles.Count == 0 ? null : await contentDocumentService.GetByUrlPathAsync(articles[0].UrlPath, cancellationToken);
        var showcase = newest is null ? EditorialShowcase.Empty : await showcaseBuilder.BuildAsync(newest, cancellationToken);
        var stage = showcase.ToStage(text["Heading"].Value, text["Introduction"].Value, trail);
        return newest is null
            ? stage
            : stage with { ActionText = text["NewestAction"].Value, ActionUrl = newest.UrlPath };
    }
}
