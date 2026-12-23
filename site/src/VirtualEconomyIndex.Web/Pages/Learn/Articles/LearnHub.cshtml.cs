using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Pages.EditorialSupport;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.QueryParameters;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Learn.Articles;

/// <summary><c>/learn/</c>: every published article and guide in one row of tiles for each game, newest first (task WEB-041 step 4).</summary>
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
    /// <summary>The articles by game; empty when nothing is published.</summary>
    public IReadOnlyList<GameGroup<EditorialTile>> Groups { get; private set; } = [];

    /// <summary>The opening of the page, with the picture of the newest article about an open game.</summary>
    public StageContent Stage { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        // Tagged before any 404, so that a cached 404 of a page number is evicted when the content import adds articles.
        Metadata.CacheTags.Add(CacheTags.Content);
        if (!PageNumberParser.TryParse(Request.Query, out var pageNumber) || pageNumber != 1)
        {
            return NotFound();
        }

        var articles = (await ArticleList.ReadAllAsync(contentDocumentService, cancellationToken)).Where(article => options.Value.IsListed(article.UrlPath)).ToList();
        var games = await gameListQuery.GetAsync(cancellationToken);
        Groups = await BuildGroupsAsync(articles, games, cancellationToken);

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
        Stage = await BuildStageAsync(articles, games, cancellationToken);
        return Page();
    }

    private async Task<IReadOnlyList<GameGroup<EditorialTile>>> BuildGroupsAsync(IReadOnlyList<ContentSummary> articles, GameListReadModel games, CancellationToken cancellationToken)
    {
        var groups = new List<GameGroup<EditorialTile>>();
        foreach (var group in GameGroups.Create(articles, article => article.GameSlug, games))
        {
            groups.Add(new GameGroup<EditorialTile>(group.Game, await showcaseBuilder.BuildTilesAsync(group.Entries.Select(article => article.UrlPath), cancellationToken)));
        }

        return groups;
    }

    private async Task<StageContent> BuildStageAsync(IReadOnlyList<ContentSummary> articles, GameListReadModel games, CancellationToken cancellationToken)
    {
        IReadOnlyList<BreadcrumbItem> trail = [.. Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path))];
        var newestOpen = articles.FirstOrDefault(article => GameGroups.IsOpen(article.GameSlug, games));
        var newest = newestOpen is null ? null : await contentDocumentService.GetByUrlPathAsync(newestOpen.UrlPath, cancellationToken);
        var showcase = newest is null ? EditorialShowcase.Empty : await showcaseBuilder.BuildAsync(newest, cancellationToken);
        var stage = showcase.ToStage(text["Heading"].Value, text["Introduction"].Value, trail) with
        {
            Choices = Groups.Count < 2 ? null : [.. Groups.Select(group => new ChoiceItem(group.Game?.ShortName ?? text["AllGames"].Value, "#" + group.Identifier))],
            ChoicesLabel = text["GamesLabel"].Value,
        };
        return newest is null
            ? stage
            : stage with { ActionText = text["NewestAction"].Value, ActionUrl = newest.UrlPath };
    }
}
