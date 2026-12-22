using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Home;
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

    public const string HomeCacheTag = "home";

    public const string AllPricesCacheTag = "prices:all";

    private readonly IGameListQuery gameListQuery;
    private readonly IHomePageQuery homePageQuery;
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
        IHomePageQuery homePageQuery,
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
        this.homePageQuery = homePageQuery;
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

    /// <summary>The most expensive of the top items that have an image, shown large in the opening showcase.</summary>
    public IReadOnlyList<HomePageTopItemReadModel> ShowcaseItems { get; private set; } = [];

    /// <summary>The next most expensive of the top items that have an image, for the gallery.</summary>
    public IReadOnlyList<HomePageTopItemReadModel> GalleryItems { get; private set; } = [];

    /// <summary>The first game with a market value, for the market strip; <c>null</c> before the first snapshot.</summary>
    public HomePageGameReadModel? MarketGame { get; private set; }

    /// <summary>The first live index with a value, for the market strip and the index section.</summary>
    public HomePageIndexReadModel? FeaturedIndex { get; private set; }

    /// <summary>The area chart of <see cref="FeaturedIndex"/>; <c>null</c> while it has fewer than two daily closes.</summary>
    public HomeIndexChart? FeaturedIndexChart { get; private set; }

    public IReadOnlyList<HomePageMoverReadModel> Gainers { get; private set; } = [];

    public IReadOnlyList<HomePageMoverReadModel> Losers { get; private set; } = [];

    /// <summary>The list of every item of the first game, for the hero and gallery links; <c>null</c> before the first game.</summary>
    public string? AllItemsPath { get; private set; }

    /// <summary>The number of items tracked across the released games.</summary>
    public int ItemCount { get; private set; }

    /// <summary>The number of marketplaces whose prices are shown.</summary>
    public int MarketplaceCount { get; private set; }

    /// <summary>The image key of a mover's item when the top items know it; <c>null</c> shows the placeholder box.</summary>
    public string? ImageKeyFor(HomePageMoverReadModel mover) =>
        imageKeysByItem.TryGetValue(mover.GameSlug + "/" + mover.ItemSlug, out var key) ? key : null;

    private Dictionary<string, string> imageKeysByItem = new(StringComparer.Ordinal);

    public IReadOnlyList<HomeArticleLink> Articles { get; private set; } = [];

    public IReadOnlyList<RenderedPageSection> Sections { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var games = await gameListQuery.GetAsync(cancellationToken);
        var context = new HomePageContext(games.Games);
        Games = await SelectGamesWithHubAsync(context.Games, cancellationToken);
        Tools = BuildTools();
        await LoadOverviewAsync(cancellationToken);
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

    private async Task LoadOverviewAsync(CancellationToken cancellationToken)
    {
        var overview = await homePageQuery.GetAsync(cancellationToken);
        var itemsWithImage = overview.TopItems
            .Where(item => !string.IsNullOrWhiteSpace(item.ImageSourceUrl))
            .OrderByDescending(item => item.ReferencePrice.Amount)
            .ThenBy(item => item.Rank)
            .ToList();
        ShowcaseItems = itemsWithImage.Take(options.ShowcaseItemCount).ToList();
        GalleryItems = itemsWithImage.Skip(ShowcaseItems.Count).Take(options.GalleryItemCount).ToList();
        imageKeysByItem = itemsWithImage
            .GroupBy(item => item.GameSlug + "/" + item.ItemSlug, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First().ImageSourceUrl!, StringComparer.Ordinal);
        MarketGame = overview.Games.FirstOrDefault(game => game.LatestListedCapitalisation is not null);
        FeaturedIndex = overview.Indexes.FirstOrDefault(index => index.Value is not null);
        FeaturedIndexChart = FeaturedIndex is null ? null : HomeIndexChart.Build(FeaturedIndex.Sparkline, FeaturedIndex.Value);
        AllItemsPath = overview.Games.Count > 0 ? "/" + overview.Games[0].Slug + "/all-items/" : null;
        Gainers = overview.Gainers.Take(options.MoverCount).ToList();
        Losers = overview.Losers.Take(options.MoverCount).ToList();
        ItemCount = overview.ItemCount;
        MarketplaceCount = overview.MarketplaceCount;
    }

    /// <summary>The page of an item, for example <c>/cs2/items/ak-47-redline/</c>.</summary>
    public static string ItemPath(string gameSlug, string itemSlug) => "/" + gameSlug + "/items/" + itemSlug + "/";

    /// <summary>The page of a variant, for example <c>/cs2/items/ak-47-redline/field-tested/</c>.</summary>
    public static string VariantPath(string gameSlug, string itemSlug, string variantSlug) => ItemPath(gameSlug, itemSlug) + variantSlug + "/";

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
        if (!await navigationService.AreArticlesServedAsync(cancellationToken))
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
