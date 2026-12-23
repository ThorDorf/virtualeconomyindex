using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Home;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.GamesMenu;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;
using VirtualEconomyIndex.Web.Pages.Movers.List;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Organization;

namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>
/// The home page <c>/</c>: a search field with one answer beside it, the games as pictures, then everything the site offers, each
/// under the word it has in the bar and answering a real question. Sections of other features are hosted through <see cref="IPageSectionLoader{TContext}"/>. A game is listed only while its hub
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
    private readonly IEnumerable<IToolHighlight> toolHighlights;
    private readonly IMarketplaceComparisonQuery comparisonQuery;
    private readonly IMoversOverviewQuery moversQuery;
    private readonly IOptions<MoversListOptions> moversOptions;
    private readonly IOptions<GamesMenuOptions> gamePictures;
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

    public HomeModel(
        IGameListQuery gameListQuery,
        IHomePageQuery homePageQuery,
        INavigationService navigationService,
        IContentDocumentService contentDocumentService,
        ToolCatalogue toolCatalogue,
        IEnumerable<IToolHighlight> toolHighlights,
        IMarketplaceComparisonQuery comparisonQuery,
        IMoversOverviewQuery moversQuery,
        IOptions<MoversListOptions> moversOptions,
        IOptions<GamesMenuOptions> gamePictures,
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
        IDisplayFormatter formatter)
    {
        this.gameListQuery = gameListQuery;
        this.homePageQuery = homePageQuery;
        this.navigationService = navigationService;
        this.contentDocumentService = contentDocumentService;
        this.toolCatalogue = toolCatalogue;
        this.toolHighlights = toolHighlights;
        this.comparisonQuery = comparisonQuery;
        this.moversQuery = moversQuery;
        this.moversOptions = moversOptions;
        this.gamePictures = gamePictures;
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
    }

    public string Heading => text["Heading"].Value;

    public string Description => text["Description"].Value;

    /// <summary>The released games whose hub answers, in the order of the game list.</summary>
    public IReadOnlyList<GameListEntryReadModel> Games { get; private set; } = [];

    /// <summary>The hub of a game, for example <c>/cs2/</c>; the same path the game switcher links to.</summary>
    public static string GameHubPath(string gameSlug) => "/" + gameSlug + "/";

    /// <summary>The way to every game, with the item that stands for it.</summary>
    public IReadOnlyList<HomeGame> GameLinks { get; private set; } = [];

    /// <summary>Items a visitor can open instead of typing, from different games where several are released.</summary>
    public IReadOnlyList<HomeExample> Examples { get; private set; } = [];

    /// <summary>Large moves of different games; empty while nothing moved.</summary>
    public IReadOnlyList<HomeMove> Moves { get; private set; } = [];

    /// <summary>True when every one of <see cref="Moves"/> is of the last 24 hours.</summary>
    public bool AreMovesOfToday { get; private set; }

    /// <summary>The item of <see cref="Offers"/>.</summary>
    public HomePageTopItemReadModel? ComparedItem { get; private set; }

    /// <summary>The price of one item on every marketplace that sells it, the lowest first.</summary>
    public IReadOnlyList<HomeOffer> Offers { get; private set; } = [];

    /// <summary>A tool with its current answer; null without tools.</summary>
    public HomeTool? Tool { get; private set; }

    /// <summary>The two pictures of the price game; empty before the first prices.</summary>
    public IReadOnlyList<string?> PlayPictures { get; private set; } = [];

    /// <summary>The item beside the star.</summary>
    public HomeWatchedItem? WatchedItem { get; private set; }

    /// <summary>The item on the opening stage: a valuable one with a colourful picture, every day another one. <c>null</c> before the first prices.</summary>
    public HomePageTopItemReadModel? ItemOfTheDay { get; private set; }

    /// <summary>The daily closes of <see cref="ItemOfTheDay"/>; empty while its history is younger than two days.</summary>
    public IReadOnlyList<ChartPoint> ItemOfTheDayPoints { get; private set; } = [];

    /// <summary>The first live index with a value, for the market strip and the index section.</summary>
    public HomePageIndexReadModel? FeaturedIndex { get; private set; }

    /// <summary>The daily closes of <see cref="FeaturedIndex"/>.</summary>
    public IReadOnlyList<ChartPoint> FeaturedIndexPoints { get; private set; } = [];

    /// <summary>The number of items tracked across the released games.</summary>
    public int ItemCount { get; private set; }

    public IReadOnlyList<EditorialTile> Articles { get; private set; } = [];

    public IReadOnlyList<RenderedPageSection> Sections { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var games = await gameListQuery.GetAsync(cancellationToken);
        var context = new HomePageContext(games.Games);
        Games = await SelectGamesWithHubAsync(context.Games, cancellationToken);
        var showpieces = (await gameShowpieceQuery.GetAsync(cancellationToken)).ToDictionary(showpiece => showpiece.GameSlug, StringComparer.Ordinal);
        GameLinks = [.. Games.Select(game => CreateGameLink(game, showpieces.GetValueOrDefault(game.Slug)))];
        await LoadOverviewAsync(showpieces, cancellationToken);
        await LoadMovesAsync(cancellationToken);
        Tool = await ReadToolAsync(cancellationToken);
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

    private HomeGame CreateGameLink(GameListEntryReadModel game, GameShowpieceReadModel? showpiece)
    {
        var drawing = gamePictures.Value.Games.GetValueOrDefault(game.Slug);
        var picture = string.IsNullOrWhiteSpace(showpiece?.ImageSourceUrl) ? drawing?.ImageKey : showpiece.ImageSourceUrl;
        return new HomeGame(
            game.Name,
            GameHubPath(game.Slug),
            picture,
            ItemTintColour.AttributeValue(drawing?.Tint),
            showpiece is null ? null : formatter.FormatShortPrice(showpiece.Price, showpiece.CurrencyCode),
            showpiece?.ItemName);
    }

    /// <summary>
    /// A rise of one game, a fall of the next; when few games moved, the next moves of the same games fill the tile.
    /// It asks for the lists of <c>/movers/</c>, which are cached.
    /// </summary>
    private async Task LoadMovesAsync(CancellationToken cancellationToken)
    {
        var overview = await moversQuery.GetAsync(moversOptions.Value.OverviewItemsPerDirection, moversOptions.Value.OverviewWallItemCount, cancellationToken);
        var moves = overview.Games
            .SelectMany((game, index) => Alternate(index % 2 == 0 ? game.Gainers : game.Losers, index % 2 == 0 ? game.Losers : game.Gainers)
                .Where(item => !string.IsNullOrWhiteSpace(item.ImageSourceUrl))
                .Select((item, rank) => (Game: game, Item: item, Rank: rank)))
            .OrderBy(move => move.Rank)
            .Take(options.MoveCount)
            .ToList();
        AreMovesOfToday = moves.All(move => move.Game.WindowKey == MoversWindowKeys.Hours24);
        Moves = [.. moves.Select(move => new HomeMove(move.Item.ItemName, move.Game.Name, move.Item.ImageSourceUrl!, move.Item.ChangePercent, move.Game.WindowKey))];
    }

    /// <summary>One of the first list, one of the second, and so on; what is left of the longer list follows.</summary>
    private static IEnumerable<T> Alternate<T>(IReadOnlyList<T> first, IReadOnlyList<T> second) =>
        first.Select((item, index) => (Item: item, Position: 2 * index))
            .Concat(second.Select((item, index) => (Item: item, Position: (2 * index) + 1)))
            .OrderBy(entry => entry.Position)
            .Select(entry => entry.Item);

    private async Task LoadOverviewAsync(Dictionary<string, GameShowpieceReadModel> showpieces, CancellationToken cancellationToken)
    {
        var overview = await homePageQuery.GetAsync(cancellationToken);
        var itemsWithImage = overview.TopItems
            .Where(item => !string.IsNullOrWhiteSpace(item.ImageSourceUrl))
            .OrderByDescending(item => item.ReferencePrice.Amount)
            .ThenBy(item => item.Rank)
            .ToList();
        await LoadItemOfTheDayAsync(itemsWithImage, cancellationToken);
        var others = itemsWithImage.Where(item => item != ItemOfTheDay).DistinctBy(item => item.ImageSourceUrl).ToList();
        PlayPictures = others.Count < 2 ? [] : [others[0].ImageSourceUrl, others[1].ImageSourceUrl];
        var known = options.ExampleGames.Select(showpieces.GetValueOrDefault).OfType<GameShowpieceReadModel>().Where(showpiece => showpiece.IsItemPageServed).ToList();
        Examples = BuildExamples(known, others);
        WatchedItem = known.LastOrDefault() is { ImageSourceUrl: not null } last
            ? new HomeWatchedItem(last.ItemName, ItemPath(last.GameSlug, last.ItemSlug), last.ImageSourceUrl, pictureColour.GetHueStep(last.ImageSourceUrl, last.GameSlug), formatter.FormatShortPrice(last.Price, last.CurrencyCode))
            : others.Skip(2).Select(item => new HomeWatchedItem(item.ItemName, ItemPath(item.GameSlug, item.ItemSlug), item.ImageSourceUrl!, pictureColour.GetHueStep(item.ImageSourceUrl), formatter.FormatPrice(item.ReferencePrice.Amount, item.ReferencePrice.CurrencyCode))).FirstOrDefault();
        await LoadOffersAsync(others, cancellationToken);
        FeaturedIndex = overview.Indexes.FirstOrDefault(index => index.Value is not null);
        FeaturedIndexPoints = FeaturedIndex?.Sparkline.Select(point => new ChartPoint(point.Date, point.Value)).ToList() ?? [];
        ItemCount = overview.ItemCount;
    }

    /// <summary>The items that stand for well-known games, then valuable items.</summary>
    private List<HomeExample> BuildExamples(IReadOnlyList<GameShowpieceReadModel> known, IReadOnlyList<HomePageTopItemReadModel> others) =>
    [
        .. known.Select(showpiece => new HomeExample(showpiece.ItemName, ItemPath(showpiece.GameSlug, showpiece.ItemSlug)))
            .Concat(others.Select(item => new HomeExample(item.ItemName, ItemPath(item.GameSlug, item.ItemSlug))))
            .DistinctBy(example => example.Path)
            .Where(example => example.Name.Length <= options.ExampleNameMaximumLength)
            .Take(options.ExampleCount),
    ];

    /// <summary>The prices of the item of the day, or of the next item that is for sale in several places.</summary>
    private async Task LoadOffersAsync(IReadOnlyList<HomePageTopItemReadModel> others, CancellationToken cancellationToken)
    {
        if (ItemOfTheDay is null)
        {
            return;
        }

        foreach (var item in others.Prepend(ItemOfTheDay).Take(options.ComparedItemAttempts))
        {
            var rows = (await comparisonQuery.GetAsync(item.VariantIdentifier, cancellationToken))?.Rows
                .OrderBy(row => row.ListedAsk.Amount)
                .Take(options.OfferCount)
                .ToList() ?? [];
            if (rows.Count < 2)
            {
                continue;
            }

            ComparedItem = item;
            Offers =
            [
                .. rows.Select(row => new HomeOffer(
                    row.MarketplaceName,
                    formatter.FormatPrice(row.ListedAsk.Amount, row.ListedAsk.CurrencyCode))),
            ];
            return;
        }
    }

    /// <summary>The first tool, in the order of its game, that has an answer at the current prices, else the first with its sentence.</summary>
    private async Task<HomeTool?> ReadToolAsync(CancellationToken cancellationToken)
    {
        var tools = toolCatalogue.GetTools(options.ToolsGameSlug);
        foreach (var tool in tools)
        {
            if (toolHighlights.FirstOrDefault(highlight => highlight.ToolSlug == tool.ToolSlug) is { } highlight
                && await highlight.GetAsync(options.ToolsGameSlug, cancellationToken) is { ImageKey: not null } answer)
            {
                return new HomeTool(QuestionOf(tool), answer.Label, answer.Value, answer.ImageKey);
            }
        }

        if (tools.Count == 0)
        {
            return null;
        }

        var texts = localizerFactory.Create(tools[0].ResourceType);
        return new HomeTool(QuestionOf(tools[0]), texts[tools[0].SummaryResourceKey].Value, null, tools[0].ImageKey);
    }

    /// <summary>What a visitor would ask, else the title of the tool.</summary>
    private string QuestionOf(IToolDescriptor tool)
    {
        var question = text["Tools.Title." + tool.ToolSlug];
        return question.ResourceNotFound ? localizerFactory.Create(tool.ResourceType)[tool.TitleResourceKey].Value : question.Value;
    }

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
