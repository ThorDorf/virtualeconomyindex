using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Home;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.GamesMenu;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Movers.List;
using VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Organization;

namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>
/// The home page <c>/</c>: a real item whose price the visitor guesses, a search field, the games as pictures, then three
/// real answers, each under the word it has in the bar. Sections of other features are hosted through <see cref="IPageSectionLoader{TContext}"/>. A game is listed only while its hub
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
    private readonly ToolCatalogue toolCatalogue;
    private readonly IEnumerable<IToolHighlight> toolHighlights;
    private readonly IMarketplaceComparisonQuery comparisonQuery;
    private readonly IMoversOverviewQuery moversQuery;
    private readonly IOptions<MoversListOptions> moversOptions;
    private readonly GameFaces gameFaces;
    private readonly IPageSectionLoader<HomePageContext> sectionLoader;
    private readonly IPagePatternBuilder pagePatternBuilder;
    private readonly IOrganizationNodeBuilder organizationNodeBuilder;
    private readonly IStringLocalizerFactory localizerFactory;
    private readonly IStringLocalizer<HomeModel> text;
    private readonly HomeShellOptions options;
    private readonly TimeProvider timeProvider;
    private readonly IItemPictureColour pictureColour;
    private readonly IDisplayFormatter formatter;

    public HomeModel(
        IGameListQuery gameListQuery,
        IHomePageQuery homePageQuery,
        INavigationService navigationService,
        ToolCatalogue toolCatalogue,
        IEnumerable<IToolHighlight> toolHighlights,
        IMarketplaceComparisonQuery comparisonQuery,
        IMoversOverviewQuery moversQuery,
        IOptions<MoversListOptions> moversOptions,
        GameFaces gameFaces,
        IPageSectionLoader<HomePageContext> sectionLoader,
        IPagePatternBuilder pagePatternBuilder,
        IOrganizationNodeBuilder organizationNodeBuilder,
        IStringLocalizerFactory localizerFactory,
        IStringLocalizer<HomeModel> text,
        IOptions<HomeShellOptions> options,
        TimeProvider timeProvider,
        IItemPictureColour pictureColour,
        IDisplayFormatter formatter,
        IOptions<HigherOrLowerOptions> gameOptions)
    {
        this.gameListQuery = gameListQuery;
        this.homePageQuery = homePageQuery;
        this.navigationService = navigationService;
        this.toolCatalogue = toolCatalogue;
        this.toolHighlights = toolHighlights;
        this.comparisonQuery = comparisonQuery;
        this.moversQuery = moversQuery;
        this.moversOptions = moversOptions;
        this.gameFaces = gameFaces;
        this.sectionLoader = sectionLoader;
        this.pagePatternBuilder = pagePatternBuilder;
        this.organizationNodeBuilder = organizationNodeBuilder;
        this.localizerFactory = localizerFactory;
        this.text = text;
        this.options = options.Value;
        this.timeProvider = timeProvider;
        this.pictureColour = pictureColour;
        this.formatter = formatter;
        NewRoundHourUtc = gameOptions.Value.NewPricesFromHourUtc;
    }

    /// <summary>The hour (Coordinated Universal Time) at which the daily rounds start.</summary>
    public int NewRoundHourUtc { get; }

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

    /// <summary>The window that all of <see cref="Moves"/> share, else null.</summary>
    public string? MovesWindowKey { get; private set; }

    /// <summary>The item of <see cref="Offers"/>.</summary>
    public HomePageTopItemReadModel? ComparedItem { get; private set; }

    /// <summary>The price of one item on every marketplace that sells it, the lowest first.</summary>
    public IReadOnlyList<HomeOffer> Offers { get; private set; } = [];

    /// <summary>A tool with its current answer; null without tools.</summary>
    public HomeTool? Tool { get; private set; }

    /// <summary>The item on the opening stage: a valuable one with a colourful picture, every day another one. <c>null</c> before the first prices.</summary>
    public HomePageTopItemReadModel? ItemOfTheDay { get; private set; }

    /// <summary>The items to guess one after the other: the item of the day, then well-known items of other games.</summary>
    public IReadOnlyList<HomeGuessRound> GuessRounds { get; private set; } = [];

    /// <summary>The number of items tracked across the released games.</summary>
    public int ItemCount { get; private set; }

    public IReadOnlyList<RenderedPageSection> Sections { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var games = await gameListQuery.GetAsync(cancellationToken);
        var context = new HomePageContext(games.Games);
        Games = await SelectGamesWithHubAsync(context.Games, cancellationToken);
        var faces = await gameFaces.GetAsync(cancellationToken);
        GameLinks = [.. Games.Select(game => CreateGameLink(game, faces.GetValueOrDefault(game.Slug) ?? GameFace.None))];
        await LoadOverviewAsync(faces, cancellationToken);
        await LoadMovesAsync(cancellationToken);
        Tool = await ReadToolAsync(cancellationToken);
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

    private static HomeGame CreateGameLink(GameListEntryReadModel game, GameFace face) =>
        new(game.Name, GameHubPath(game.Slug), face.ImageKey, face.Tint, face.FillsTile);

    /// <summary>
    /// A rise of one game, a fall of the next; when few games moved, the next moves of the same games fill the tile.
    /// It asks for the lists of <c>/movers/</c>, which are cached.
    /// </summary>
    private async Task LoadMovesAsync(CancellationToken cancellationToken)
    {
        var overview = await moversQuery.GetAsync(moversOptions.Value.OverviewItemsPerDirection, moversOptions.Value.OverviewWallItemCount, cancellationToken);
        var moves = overview.Games
            .SelectMany((game, index) => Alternate(index % 2 == 0 ? game.Gainers : game.Losers, index % 2 == 0 ? game.Losers : game.Gainers)
                .Where(item => ItemDrawing.RealPicture(item.ImageSourceUrl) is { Length: > 0 } && item.ItemName.Length <= options.MoveNameMaximumLength)
                .Select((item, rank) => (Game: game, Item: item, Rank: rank)))
            .OrderBy(move => move.Rank)
            .Take(options.MoveCount)
            .ToList();
        MovesWindowKey = moves.Select(move => move.Game.WindowKey).Distinct().ToList() is [var shared] ? shared : null;
        Moves = [.. moves.Select(move => new HomeMove(move.Item.ItemName, move.Game.Name, move.Item.ImageSourceUrl!, move.Item.ChangePercent, move.Game.WindowKey))];
    }

    /// <summary>One of the first list, one of the second, and so on; what is left of the longer list follows.</summary>
    private static IEnumerable<T> Alternate<T>(IReadOnlyList<T> first, IReadOnlyList<T> second) =>
        first.Select((item, index) => (Item: item, Position: 2 * index))
            .Concat(second.Select((item, index) => (Item: item, Position: (2 * index) + 1)))
            .OrderBy(entry => entry.Position)
            .Select(entry => entry.Item);

    private async Task LoadOverviewAsync(IReadOnlyDictionary<string, GameFace> faces, CancellationToken cancellationToken)
    {
        var overview = await homePageQuery.GetAsync(cancellationToken);
        var itemsWithImage = overview.TopItems
            .Where(item => ItemDrawing.RealPicture(item.ImageSourceUrl) is { Length: > 0 })
            .OrderByDescending(item => item.ReferencePrice.Amount)
            .ThenBy(item => item.Rank)
            .ToList();
        ChooseItemOfTheDay(itemsWithImage);
        GuessRounds = BuildGuessRounds(faces);
        var others = itemsWithImage.Where(item => item != ItemOfTheDay).DistinctBy(item => item.ImageSourceUrl).ToList();
        var known = options.ExampleGames.Select(game => faces.GetValueOrDefault(game)?.Showpiece).OfType<GameShowpieceReadModel>().Where(showpiece => showpiece.IsItemPageServed).ToList();
        Examples = BuildExamples(known, others);
        await LoadOffersAsync(others, cancellationToken);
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

    /// <summary>The prices of a valuable item that is for sale in several places; not the item of the day while there is another, because that would give the answer away.</summary>
    private async Task LoadOffersAsync(IReadOnlyList<HomePageTopItemReadModel> others, CancellationToken cancellationToken)
    {
        if (ItemOfTheDay is null)
        {
            return;
        }

        foreach (var item in others.Append(ItemOfTheDay).Take(options.ComparedItemAttempts))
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

    /// <summary>The first tool, in the order of its game, that has an answer at the current prices, or null.</summary>
    private async Task<HomeTool?> ReadToolAsync(CancellationToken cancellationToken)
    {
        foreach (var tool in toolCatalogue.GetTools(options.ToolsGameSlug))
        {
            if (toolHighlights.FirstOrDefault(highlight => highlight.ToolSlug == tool.ToolSlug) is { } highlight
                && await highlight.GetAsync(options.ToolsGameSlug, cancellationToken) is { ImageKey: not null } answer)
            {
                return new HomeTool(QuestionOf(tool), answer.Label, answer.Value, answer.ImageKey);
            }
        }

        return null;
    }

    /// <summary>What a visitor would ask, else the title of the tool.</summary>
    private string QuestionOf(IToolDescriptor tool)
    {
        var question = text["Tools.Title." + tool.ToolSlug];
        return question.ResourceNotFound ? localizerFactory.Create(tool.ResourceType)[tool.TitleResourceKey].Value : question.Value;
    }

    private void ChooseItemOfTheDay(List<HomePageTopItemReadModel> itemsWithImage)
    {
        if (itemsWithImage.Count == 0)
        {
            return;
        }

        var valuable = itemsWithImage.Where(item => item.ReferencePrice.Amount >= options.ItemOfTheDayMinimumPrice).ToList();
        var striking = valuable.Where(item => pictureColour.HasClearColour(item.ImageSourceUrl)).ToList();
        var candidates = striking.Count > 0 ? striking : valuable.Count > 0 ? valuable : itemsWithImage;
        ItemOfTheDay = candidates[DayNumber % Math.Min(candidates.Count, options.ItemOfTheDayCandidateCount)];
    }

    private int DayNumber => DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime).DayNumber;

    private List<HomeGuessRound> BuildGuessRounds(IReadOnlyDictionary<string, GameFace> faces)
    {
        if (ItemOfTheDay is not { ImageSourceUrl: { } firstPicture } first)
        {
            return [];
        }

        var gameNames = Games.ToDictionary(game => game.Slug, game => game.Name, StringComparer.Ordinal);
        var others = Games
            .Where(game => game.Slug != first.GameSlug && faces.GetValueOrDefault(game.Slug) is { FillsTile: false })
            .Select(game => faces[game.Slug].Showpiece)
            .OfType<GameShowpieceReadModel>()
            .Where(item => item.IsItemPageServed && item.ItemName.Length <= options.MoveNameMaximumLength && ItemDrawing.RealPicture(item.ImageSourceUrl) is { Length: > 0 })
            .ToList();
        var start = others.Count == 0 ? 0 : DayNumber * (options.GuessRoundCount - 1) % others.Count;
        return
        [
            CreateRound(first.ItemName, first.GameSlug, first.ItemSlug, firstPicture, first.ReferencePrice.Amount, first.ReferencePrice.CurrencyCode, 0),
            .. others.Skip(start).Concat(others.Take(start)).Take(options.GuessRoundCount - 1)
                .Select((item, index) => CreateRound(item.ItemName, item.GameSlug, item.ItemSlug, item.ImageSourceUrl!, item.Price, item.CurrencyCode, index + 1)),
        ];

        HomeGuessRound CreateRound(string itemName, string gameSlug, string itemSlug, string imageKey, decimal price, string currencyCode, int number) => new(
            itemName,
            gameNames.GetValueOrDefault(gameSlug, string.Empty),
            ItemPath(gameSlug, itemSlug),
            imageKey,
            ItemTintColour.AttributeValue(pictureColour.GetHueStep(imageKey, gameSlug)),
            formatter.FormatShortPrice(price, currencyCode),
            BuildGuesses(price, currencyCode, (DayNumber + (number * 2)) % options.GuessCount));
    }

    /// <summary>The right price between wrong ones that are clearly apart; its place changes with the day and the round.</summary>
    private HomeGuess[] BuildGuesses(decimal price, string currencyCode, int place) =>
        [
            .. Enumerable.Range(0, options.GuessCount).Select(index => new HomeGuess(
                RoundPriceText(price * (decimal)Math.Pow(options.GuessStep, index - place), currencyCode),
                index == place)),
        ];

    /// <summary>A price with two leading digits, such as <c>$1,500</c>.</summary>
    private string RoundPriceText(decimal price, string currencyCode)
    {
        var step = (decimal)Math.Pow(10, Math.Floor(Math.Log10((double)price)) - 1);
        var priceText = formatter.FormatShortPrice(Math.Round(price / step) * step, currencyCode);
        return priceText.EndsWith(".00", StringComparison.Ordinal)
            ? priceText[..^3]
            : priceText.Replace(".0K", "K", StringComparison.Ordinal).Replace(".0M", "M", StringComparison.Ordinal).Replace(".0B", "B", StringComparison.Ordinal);
    }

    /// <summary>The page of an item, for example <c>/cs2/items/ak-47-redline/</c>.</summary>
    public static string ItemPath(string gameSlug, string itemSlug) => "/" + gameSlug + "/items/" + itemSlug + "/";
}
