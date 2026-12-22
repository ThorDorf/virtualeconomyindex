using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Organization;

namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>
/// The home page <c>/</c> in its first form (WEB-008): the page header, the games, the tools and the latest articles, with
/// the sections of later tasks hosted through <see cref="IPageSectionLoader{TContext}"/>. A game is listed only while its hub
/// answers, that is while a <see cref="NavigationArea.HeaderGameMenu"/> entry links to it (owner report 2026-12-20: the
/// link to <c>/cs2/</c> answered 404 before the game hub was built); the sections still receive every released game.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Home)]
public sealed class HomeModel : PublicPageModel
{
    public const string Path = "/";

    /// <summary>The learn hub; its header entry says that the articles are served.</summary>
    public const string LearnHubPath = "/learn/";

    public const string HomeCacheTag = "home";

    public const string AllPricesCacheTag = "prices:all";

    private readonly IGameListQuery gameListQuery;
    private readonly INavigationService navigationService;
    private readonly IContentDocumentService contentDocumentService;
    private readonly ToolCatalogue toolCatalogue;
    private readonly IPageSectionLoader<HomePageContext> sectionLoader;
    private readonly IPagePatternBuilder pagePatternBuilder;
    private readonly IOrganizationNodeBuilder organizationNodeBuilder;
    private readonly IStringLocalizerFactory localizerFactory;
    private readonly IStringLocalizer<HomeModel> text;
    private readonly HomeShellOptions options;

    public HomeModel(
        IGameListQuery gameListQuery,
        INavigationService navigationService,
        IContentDocumentService contentDocumentService,
        ToolCatalogue toolCatalogue,
        IPageSectionLoader<HomePageContext> sectionLoader,
        IPagePatternBuilder pagePatternBuilder,
        IOrganizationNodeBuilder organizationNodeBuilder,
        IStringLocalizerFactory localizerFactory,
        IStringLocalizer<HomeModel> text,
        IOptions<HomeShellOptions> options)
    {
        this.gameListQuery = gameListQuery;
        this.navigationService = navigationService;
        this.contentDocumentService = contentDocumentService;
        this.toolCatalogue = toolCatalogue;
        this.sectionLoader = sectionLoader;
        this.pagePatternBuilder = pagePatternBuilder;
        this.organizationNodeBuilder = organizationNodeBuilder;
        this.localizerFactory = localizerFactory;
        this.text = text;
        this.options = options.Value;
    }

    public string Heading => text["Heading"].Value;

    public string Description => text["Description"].Value;

    /// <summary>The released games whose hub answers, in the order of the game list.</summary>
    public IReadOnlyList<GameListEntryReadModel> Games { get; private set; } = [];

    /// <summary>The hub of a game, for example <c>/cs2/</c>; the same path the game switcher links to.</summary>
    public static string GameHubPath(string gameSlug) => "/" + gameSlug + "/";

    public IReadOnlyList<HomeToolLink> Tools { get; private set; } = [];

    public IReadOnlyList<HomeArticleLink> Articles { get; private set; } = [];

    public IReadOnlyList<RenderedPageSection> Sections { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var games = await gameListQuery.GetAsync(cancellationToken);
        var context = new HomePageContext(games.Games);
        Games = await SelectGamesWithHubAsync(context.Games, cancellationToken);
        Tools = BuildTools();
        Articles = await BuildArticlesAsync(cancellationToken);
        Sections = await sectionLoader.LoadAsync(context, cancellationToken);

        this.SetPageType(WebPageTypes.Home);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["Title"].Value);
        Metadata.Description = Description;
        Metadata.CanonicalPath = Path;
        Metadata.IndexState = IndexState.Indexable;
        Metadata.CacheTags.Add(HomeCacheTag);
        Metadata.CacheTags.Add(AllPricesCacheTag);
        foreach (var node in organizationNodeBuilder.Build())
        {
            Metadata.StructuredData.Add(node);
        }

        return Page();
    }

    private async Task<List<GameListEntryReadModel>> SelectGamesWithHubAsync(IReadOnlyList<GameListEntryReadModel> games, CancellationToken cancellationToken)
    {
        var hubEntries = await navigationService.GetEntriesAsync(NavigationArea.HeaderGameMenu, cancellationToken);
        var hubPaths = hubEntries.Select(entry => entry.Path).ToHashSet(StringComparer.Ordinal);
        return games.Where(game => hubPaths.Contains(GameHubPath(game.Slug))).ToList();
    }

    private List<HomeToolLink> BuildTools()
    {
        var links = new List<HomeToolLink>();
        foreach (var descriptor in toolCatalogue.GetTools(options.ToolsGameSlug).Take(options.ToolLinkCount))
        {
            var toolText = localizerFactory.Create(descriptor.ResourceType);
            links.Add(new HomeToolLink(
                toolText[descriptor.TitleResourceKey].Value,
                toolText[descriptor.SummaryResourceKey].Value,
                $"/{descriptor.GameSlug}/tools/{descriptor.ToolSlug}/"));
        }

        return links;
    }

    private async Task<List<HomeArticleLink>> BuildArticlesAsync(CancellationToken cancellationToken)
    {
        // The articles are linked once the Learn pages that serve them are in the header.
        var headerEntries = await navigationService.GetEntriesAsync(NavigationArea.Header, cancellationToken);
        if (!headerEntries.Any(entry => string.Equals(entry.Path, LearnHubPath, StringComparison.Ordinal)))
        {
            return [];
        }

        var summaries = await contentDocumentService.ListAsync(ContentType.Article, 1, cancellationToken);
        return summaries
            .OrderByDescending(summary => summary.PublishedOn ?? summary.UpdatedOn)
            .Take(options.LatestArticleCount)
            .Select(summary => new HomeArticleLink(summary.Title, summary.Description, summary.UrlPath))
            .ToList();
    }
}
