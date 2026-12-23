using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.GlossaryTermLayout;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.EditorialSupport;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Glossary.Terms;

/// <summary><c>/glossary/</c>: every published term with its picture, grouped by game (task WEB-042 step 5).</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Editorial)]
public sealed class GlossaryHubModel(
    IContentDocumentService contentDocumentService,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IGameListQuery gameListQuery,
    IEditorialShowcaseBuilder showcaseBuilder,
    IStringLocalizer<GlossaryHubModel> text) : PublicPageModel
{
    /// <summary>The terms by game, each group in alphabetical order; empty when no term is published.</summary>
    public IReadOnlyList<GameGroup<GlossaryLink>> Groups { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        // A term of a game that is not open yet keeps its page, but the list does not promise the game.
        var games = await gameListQuery.GetAsync(cancellationToken);
        var terms = (await GlossaryTermList.ReadAllAsync(contentDocumentService, cancellationToken))
            .Where(term => term.GameSlug is null || games.Games.Any(game => game.Slug == term.GameSlug))
            .ToList();
        Groups = await BuildGroupsAsync(terms, games, cancellationToken);

        this.SetPageType(WebPageTypes.EditorialHub);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["Title"].Value);
        Metadata.Description = text["Description"].Value;
        Metadata.CanonicalPath = GlossaryPaths.Hub;
        Metadata.IndexState = IndexState.Indexable;
        Metadata.CacheTags.Add(CacheTags.Content);
        if (terms.Count > 0)
        {
            Metadata.ContentModifiedAtUtc = terms.Max(term => term.UpdatedOn).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        }

        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text["Heading"].Value, null),
        ];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
        return Page();
    }

    private async Task<IReadOnlyList<GameGroup<GlossaryLink>>> BuildGroupsAsync(IReadOnlyList<ContentSummary> terms, GameListReadModel games, CancellationToken cancellationToken)
    {
        var groups = new List<GameGroup<GlossaryLink>>();
        foreach (var group in GameGroups.Create(terms, term => term.GameSlug, games))
        {
            var links = await GlossaryTermList.BuildLinksAsync(contentDocumentService, showcaseBuilder, group.Entries, cancellationToken);
            groups.Add(new GameGroup<GlossaryLink>(group.Game, [.. links.OrderBy(link => link.Text, StringComparer.OrdinalIgnoreCase)]));
        }

        return groups;
    }
}
