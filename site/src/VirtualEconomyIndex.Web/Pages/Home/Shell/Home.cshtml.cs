using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Home;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;
using VirtualEconomyIndex.Web.Pages.Items.Item;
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
    private readonly IPriceHistoryQuery priceHistoryQuery;
    private readonly TimeProvider timeProvider;
    private readonly IItemPictureColour pictureColour;
    private readonly IGameShowpieceQuery gameShowpieceQuery;
    private readonly IEditorialShowcaseBuilder showcaseBuilder;
    private readonly IDisplayFormatter formatter;
    private readonly PlacePictureOptions placePictures;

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
        IOptions<HomeShellOptions> options,
        IPriceHistoryQuery priceHistoryQuery,
        TimeProvider timeProvider,
        IItemPictureColour pictureColour,
        IGameShowpieceQuery gameShowpieceQuery,
        IEditorialShowcaseBuilder showcaseBuilder,
        IDisplayFormatter formatter,
        IOptions<PlacePictureOptions> placePictures)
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
        this.priceHistoryQuery = priceHistoryQuery;
        this.timeProvider = timeProvider;
        this.pictureColour = pictureColour;
        this.gameShowpieceQuery = gameShowpieceQuery;
        this.showcaseBuilder = showcaseBuilder;
        this.formatter = formatter;
        this.placePictures = placePictures.Value;
    }

    public string Heading => text["Heading"].Value;

    public string Description => text["Description"].Value;

    /// <summary>The released games whose hub answers, in the order of the game list.</summary>
    public IReadOnlyList<GameListEntryReadModel> Games { get; private set; } = [];

    /// <summary>Each game standing on its best known item; empty while only one game has prices.</summary>
    public IReadOnlyList<ItemGraphTileContent> GameTiles { get; private set; } = [];

    /// <summary>The hub of a game, for example <c>/cs2/</c>; the same path the game switcher links to.</summary>
    public static string GameHubPath(string gameSlug) => "/" + gameSlug + "/";

    public IReadOnlyList<HomeToolLink> Tools { get; private set; } = [];

    /// <summary>The item on the opening stage: a valuable one with a colourful picture, every day another one. <c>null</c> before the first prices.</summary>
    public HomePageTopItemReadModel? ItemOfTheDay { get; private set; }

    /// <summary>The daily closes of <see cref="ItemOfTheDay"/>; empty while its history is younger than two days.</summary>
    public IReadOnlyList<ChartPoint> ItemOfTheDayPoints { get; private set; } = [];

    /// <summary>The most expensive of the top items that have a picture.</summary>
    public IReadOnlyList<HomePageTopItemReadModel> ValuableItems { get; private set; } = [];

    /// <summary>The first game with a market value, for the market strip; <c>null</c> before the first snapshot.</summary>
    public HomePageGameReadModel? MarketGame { get; private set; }

    /// <summary>The first live index with a value, for the market strip and the index section.</summary>
    public HomePageIndexReadModel? FeaturedIndex { get; private set; }

    /// <summary>The daily closes of <see cref="FeaturedIndex"/>.</summary>
    public IReadOnlyList<ChartPoint> FeaturedIndexPoints { get; private set; } = [];

    public IReadOnlyList<HomePageMoverReadModel> Gainers { get; private set; } = [];

    public IReadOnlyList<HomePageMoverReadModel> Losers { get; private set; } = [];

    /// <summary>The list of every item of the first game; <c>null</c> before the first prices.</summary>
    public string? AllItemsPath { get; private set; }

    /// <summary>The number of items tracked across the released games.</summary>
    public int ItemCount { get; private set; }

    /// <summary>The number of marketplaces whose prices are shown.</summary>
    public int MarketplaceCount { get; private set; }

    public IReadOnlyList<EditorialTile> Articles { get; private set; } = [];

    public IReadOnlyList<RenderedPageSection> Sections { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var games = await gameListQuery.GetAsync(cancellationToken);
        var context = new HomePageContext(games.Games);
        Games = await SelectGamesWithHubAsync(context.Games, cancellationToken);
        GameTiles = BuildGameTiles(await gameShowpieceQuery.GetAsync(cancellationToken));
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

    private List<ItemGraphTileContent> BuildGameTiles(IReadOnlyList<GameShowpieceReadModel> showpieces)
    {
        var tiles = Games
            .Join(showpieces, game => game.Slug, showpiece => showpiece.GameSlug, (game, showpiece) => new ItemGraphTileContent(
                game.Name,
                GameHubPath(game.Slug),
                showpiece.ImageSourceUrl,
                pictureColour.GetHueStep(showpiece.ImageSourceUrl, game.Slug),
                DailyCloses: [.. showpiece.Closes.Select(close => close.Value)])
            {
                ValueText = formatter.FormatShortPrice(showpiece.Price, showpiece.CurrencyCode),
                Note = showpiece.ItemName,
            })
            .ToList();
        return tiles.Count > 1 ? tiles : [];
    }

    private async Task LoadOverviewAsync(CancellationToken cancellationToken)
    {
        var overview = await homePageQuery.GetAsync(cancellationToken);
        var itemsWithImage = overview.TopItems
            .Where(item => !string.IsNullOrWhiteSpace(item.ImageSourceUrl))
            .OrderByDescending(item => item.ReferencePrice.Amount)
            .ThenBy(item => item.Rank)
            .ToList();
        ValuableItems = itemsWithImage.Take(options.ValuableItemCount).ToList();
        await LoadItemOfTheDayAsync(itemsWithImage, cancellationToken);
        MarketGame = overview.Games.FirstOrDefault(game => game.LatestListedCapitalisation > 0m);
        FeaturedIndex = overview.Indexes.FirstOrDefault(index => index.Value is not null);
        FeaturedIndexPoints = FeaturedIndex?.Sparkline.Select(point => new ChartPoint(point.Date, point.Value)).ToList() ?? [];
        AllItemsPath = overview.Games.Count > 0 ? "/" + overview.Games[0].Slug + "/all-items/" : null;
        Gainers = SelectMovers(overview.Gainers, []);
        Losers = SelectMovers(overview.Losers, Gainers);
        ItemCount = overview.ItemCount;
        MarketplaceCount = overview.MarketplaceCount;
    }

    /// <summary>One card per item, items with a picture first; the order of the largest move is kept within both.</summary>
    private List<HomePageMoverReadModel> SelectMovers(IReadOnlyList<HomePageMoverReadModel> movers, IReadOnlyList<HomePageMoverReadModel> shown) =>
        movers
            .ExceptBy(shown.Select(ItemKey), ItemKey)
            .DistinctBy(ItemKey)
            .OrderBy(mover => string.IsNullOrWhiteSpace(mover.ImageSourceUrl))
            .Take(options.MoverCount)
            .ToList();

    private static string ItemKey(HomePageMoverReadModel mover) => mover.GameSlug + "/" + mover.ItemSlug;

    private async Task LoadItemOfTheDayAsync(List<HomePageTopItemReadModel> itemsWithImage, CancellationToken cancellationToken)
    {
        if (itemsWithImage.Count == 0)
        {
            return;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var valuable = itemsWithImage.Where(item => item.ReferencePrice.Amount >= options.ItemOfTheDayMinimumPrice).ToList();
        var striking = valuable.Where(item => pictureColour.HasClearColour(item.ImageSourceUrl)).ToList();
        var candidates = striking.Count > 0 ? striking : valuable.Count > 0 ? valuable : itemsWithImage;
        ItemOfTheDay = candidates[DateOnly.FromDateTime(now).DayNumber % Math.Min(candidates.Count, options.ItemOfTheDayCandidateCount)];
        var history = await priceHistoryQuery.GetAsync(
            ItemOfTheDay.VariantIdentifier,
            marketplaceIdentifier: null,
            now.Date.AddDays(-options.ItemOfTheDayHistoryDays),
            now,
            PriceHistoryGranularity.Daily,
            cancellationToken);
        ItemOfTheDayPoints = (history?.Points ?? [])
            .Select(point => new ChartPoint(DateOnly.FromDateTime(point.PeriodStartUtc), point.Close, point.IsCarriedForward))
            .ToList();
    }

    /// <summary>The page of an item, for example <c>/cs2/items/ak-47-redline/</c>.</summary>
    public static string ItemPath(string gameSlug, string itemSlug) => "/" + gameSlug + "/items/" + itemSlug + "/";

    /// <summary>The page of an index, for example <c>/indexes/cs2-100/</c>.</summary>
    public static string IndexPath(string indexSlug) => "/indexes/" + indexSlug + "/";

    /// <summary>The page of a variant, for example <c>/cs2/items/ak-47-redline/field-tested/</c>.</summary>
    public static string VariantPath(string gameSlug, string itemSlug, string variantSlug) => ItemPath(gameSlug, itemSlug) + variantSlug + "/";

    /// <summary>
    /// The page that shows the price of a mover: its variant page while that is served, else the item page on that variant.
    /// </summary>
    public static string MoverPath(HomePageMoverReadModel mover)
    {
        ArgumentNullException.ThrowIfNull(mover);
        return mover.IsVariantPageServed
            ? VariantPath(mover.GameSlug, mover.ItemSlug, mover.VariantSlug)
            : ItemPageBodyBuilder.ItemPath(mover.GameSlug, mover.ItemSlug);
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
                $"/{descriptor.GameSlug}/tools/{descriptor.ToolSlug}/",
                descriptor.Tint,
                placePictures.Find(descriptor.ToolSlug)));
        }

        return links;
    }

    private async Task<IReadOnlyList<EditorialTile>> BuildArticlesAsync(CancellationToken cancellationToken)
    {
        if (!await navigationService.AreArticlesServedAsync(cancellationToken))
        {
            return [];
        }

        var summaries = await contentDocumentService.ListAsync(ContentType.Article, 1, cancellationToken);
        return await showcaseBuilder.BuildTilesAsync(
            summaries
                .OrderByDescending(summary => summary.PublishedOn ?? summary.UpdatedOn)
                .Take(options.LatestArticleCount)
                .Select(summary => summary.UrlPath),
            cancellationToken);
    }
}
