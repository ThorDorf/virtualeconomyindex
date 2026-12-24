using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.EditorialSupport;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.QueryParameters;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Learn.Articles;

/// <summary><c>/learn/</c>: every published article in one grid: those the configuration puts first, then the newest.</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Editorial)]
public sealed class LearnHubModel(
    IContentDocumentService contentDocumentService,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IEditorialShowcaseBuilder showcaseBuilder,
    IGameListQuery gameListQuery,
    IOptions<LearnOptions> options,
    IStringLocalizer<LearnHubModel> text) : PublicPageModel
{
    /// <summary>The articles about open games; empty when nothing is published.</summary>
    public IReadOnlyList<EditorialTile> Tiles { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        // Tagged before any 404, so that a cached 404 of a page number is evicted when the content import adds articles.
        Metadata.CacheTags.Add(CacheTags.Content);
        if (!PageNumberParser.TryParse(Request.Query, out var pageNumber) || pageNumber != 1)
        {
            return NotFound();
        }

        var games = await gameListQuery.GetAsync(cancellationToken);
        var articles = (await ArticleList.ReadAllAsync(contentDocumentService, cancellationToken))
            .Where(article => options.Value.IsListed(article.UrlPath) && GameGroups.IsOpen(article.GameSlug, games))
            .OrderBy(article => options.Value.PlaceOf(article.UrlPath))
            .ToList();
        Tiles = await showcaseBuilder.BuildTilesAsync(articles.Select(article => article.UrlPath), cancellationToken);

        this.SetPageType(WebPageTypes.EditorialHub);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["Title"].Value);
        Metadata.Description = text["Description"].Value;
        Metadata.CanonicalPath = LearnPaths.Hub;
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
        Metadata.OpenGraph.Card = new PageShareCard(text["ShareCardTitle"].Value, Tiles.Select(tile => new PageShareCardTile(tile.Content.ImageKey)));
        return Page();
    }
}
