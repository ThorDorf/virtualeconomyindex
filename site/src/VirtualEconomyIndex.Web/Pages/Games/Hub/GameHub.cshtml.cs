using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ColourWall;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.PriceTape;
using VirtualEconomyIndex.Web.Pages.ColourWalls;
using VirtualEconomyIndex.Web.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Pages.Movers.List;
using VirtualEconomyIndex.Web.Pages.RouteMaps;
using VirtualEconomyIndex.Web.Pages.Games.Markets;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>
/// The start page of a game, <c>/{game}/</c> (task WEB-017): its best known item on a stage with the line of its price, the items
/// every player knows, games to play, what moved, and what only this game has. The host of the sections of other features.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.GameHub)]
public sealed class GameHubModel(
    IGameHubQuery gameHubQuery,
    IGameListQuery gameListQuery,
    IIndexPageQuery indexPageQuery,
    IMarketMapQuery marketMapQuery,
    HomeStageBuilder stageBuilder,
    GameHubItemReader itemReader,
    GameHubPlayBuilder playBuilder,
    MarketsReader marketsReader,
    GameHubMoreBuilder moreBuilder,
    ColourWallReader colourWalls,
    RouteMapBuilder routeMaps,
    IPageIndexStateResolver indexStates,
    IPageSectionLoader<GameHubContext> sectionLoader,
    IPagePatternBuilder pagePatternBuilder,
    LeagueNames leagueNames,
    IWebPageNodeBuilder webPageNodeBuilder,
    IDisplayFormatter formatter,
    IStringLocalizer<GameHubModel> text,
    IOptions<GameHubOptions> options,
    IOptions<MarketsOptions> marketsOptions) : PublicPageModel
{
    private const char NoBreakSpace = '\u00A0';

    /// <summary>The whole heading, such as "Counter-Strike 2 skin prices".</summary>
    public string Heading { get; private set; } = string.Empty;

    /// <summary>The name of the game, which stands large at the start of <see cref="Heading"/>.</summary>
    public string GameName { get; private set; } = string.Empty;

    public string GameSlug { get; private set; } = string.Empty;

    /// <summary>The short name that chooses the wording of the game.</summary>
    public string GameShortName { get; private set; } = string.Empty;

    /// <summary>The game with its best known item, or null while the game is not released.</summary>
    public HomeGame? Game { get; private set; }

    /// <summary>The moving prices above the stage.</summary>
    public IReadOnlyList<PriceTapeEntry> Tape { get; private set; } = [];

    /// <summary>The number of items as text, or null while the game is not released.</summary>
    public string? ItemCountText { get; private set; }

    public string AllItemsPath => GameHubPaths.AllItems(GameSlug);

    public IReadOnlyList<GameHubItem> KnownItems { get; private set; } = [];

    /// <summary>The largest price gaps between marketplaces; empty for a game with one place to trade.</summary>
    public IReadOnlyList<MarketGap> Gaps { get; private set; } = [];

    /// <summary>The categories that are chosen by picture.</summary>
    public IReadOnlyList<GameHubCategoryCard> Categories { get; private set; } = [];

    /// <summary>The other categories, by name; empty for most games.</summary>
    public IReadOnlyList<GameHubCategoryCard> MoreCategories { get; private set; } = [];

    public IReadOnlyList<GameHubPlayPanel> PlayPanels { get; private set; } = [];

    public GameHubMoves? Moves { get; private set; }

    /// <summary>The full list of rises, or null while it is hidden.</summary>
    public string? MoversPath { get; private set; }

    /// <summary>The wall of items that are a colour, or null for a game without one.</summary>
    public ColourWallContent? ColourWall { get; private set; }

    /// <summary>The best trip between the markets of the game, or null for a game without a map or a day without one.</summary>
    public RouteMapPageModel? RouteMap { get; private set; }

    /// <summary>What only this game has.</summary>
    public IReadOnlyList<RenderedPageSection> Sections { get; private set; } = [];

    /// <summary>The other pages of the game.</summary>
    public IReadOnlyList<GameHubMoreTile> More { get; private set; } = [];

    public string SourceMethodologyPath => options.Value.SourceMethodologyPath;

    public async Task<IActionResult> OnGetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        var hub = await gameHubQuery.GetAsync(gameSlug, cancellationToken);
        if (hub is null)
        {
            return NotFound();
        }

        GameSlug = hub.Game.Slug;
        var games = await gameListQuery.GetAsync(cancellationToken);
        var listEntry = games.Games.FirstOrDefault(game => game.GameIdentifier == hub.Game.Identifier);
        GameShortName = listEntry?.ShortName ?? hub.Game.Name;
        FillMetadata(hub, listEntry);
        GameName = WithNumberInRow(hub.Game.Name);
        Heading = Heading.Replace(hub.Game.Name, GameName, StringComparison.Ordinal);

        if (listEntry is not null)
        {
            Game = (await stageBuilder.BuildGamesAsync([listEntry], cancellationToken))[0];
            ItemCountText = formatter.FormatCount(listEntry.ItemCount, CountContext.Table);
        }

        KnownItems = await itemReader.ReadKnownAsync(GameSlug, Game?.Star?.Path, cancellationToken);
        Gaps = await marketsReader.ReadAsync(GameSlug, cancellationToken) is { } markets
            ? [.. (markets.Trades.Count > 0 ? markets.Trades : markets.Differences).Take(marketsOptions.Value.HubItemCount)]
            : [];
        Moves = await itemReader.ReadMovesAsync(GameSlug, cancellationToken);
        MoversPath = await indexStates.ResolveAsync(MoversPaths.Gainers(GameSlug), cancellationToken) == IndexState.Hidden ? null : MoversPaths.Gainers(GameSlug);
        Tape = BuildTape();
        PlayPanels = await playBuilder.BuildAsync(GameSlug, KnownItems, cancellationToken);

        var categories = await BuildCategoriesAsync(hub, cancellationToken);
        Categories = [.. categories.Take(options.Value.CategoryPictureCount)];
        MoreCategories = [.. categories.Skip(options.Value.CategoryPictureCount)];

        ColourWall = await colourWalls.ReadForGameAsync(GameSlug, cancellationToken);
        RouteMap = await routeMaps.BuildForGameAsync(GameSlug, cancellationToken);
        var sections = await sectionLoader.LoadAsync(new GameHubContext(hub), cancellationToken);
        Sections = [.. sections.Where(section => !GameHubMoreBuilder.IsListOfPages(section))];
        More = await moreBuilder.BuildAsync(
            hub, sections, Moves is null ? MoversPath : null, await ReadIndexAsync(hub, cancellationToken), KnownItems.Count > 0 ? KnownItems[^1].ImageKey : null, cancellationToken);
        Metadata.OpenGraph.Card = new PageShareCard(
            Heading,
            KnownItems.Select(item => new PageShareCardTile(item.ImageKey, item.CardPriceText)).Prepend(new PageShareCardTile(Game?.Star?.ImageKey, Game?.Star?.CardPriceText)));
        return Page();
    }

    /// <summary>A number at the end of the name of a game does not start the next row.</summary>
    private static string WithNumberInRow(string gameName) =>
        gameName.LastIndexOf(' ') is var space and >= 0 && char.IsAsciiDigit(gameName[^1])
            ? gameName[..space] + NoBreakSpace + gameName[(space + 1)..]
            : gameName;

    /// <summary>The best known items, with the largest moves of the week between them; empty when the same few would pass again and again.</summary>
    private List<PriceTapeEntry> BuildTape()
    {
        var star = Game?.Star is { ChangePercent: not null } item ? new[] { new PriceTapeEntry(item.Name, item.Path, item.ImageKey, item.PriceText, item.ChangePercent) } : [];
        var moves = Moves is { IsWeek: true } week ? week.Up.Zip(week.Down, (up, down) => new[] { up, down }).SelectMany(pair => pair) : [];
        List<PriceTapeEntry> tape =
        [
            .. star,
            .. KnownItems.Concat(moves)
                .Where(known => known.ChangePercent is not null)
                .DistinctBy(known => known.Path)
                .Select(known => new PriceTapeEntry(known.Name, known.Path, known.ImageKey!, known.PriceText, known.ChangePercent)),
        ];
        return tape.Count >= options.Value.TapeMinimumItemCount ? tape : [];
    }

    private void FillMetadata(GameHubReadModel hub, GameListEntryReadModel? listEntry)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["gameTag"] = listEntry?.ShortName ?? hub.Game.Name,
            ["gameName"] = hub.Game.Name,
            ["league"] = leagueNames.Of(hub.Game.Slug),

            // No read model of this page counts the marketplaces (convention W10), so the sentence names no number.
            ["marketplaceCount"] = text["MarketplaceCountInWords"].Value,
        };
        var pattern = formatter.PricesAreConvertible ? PagePatternType.GameHub : PagePatternType.GameHubInGameCurrency;
        Heading = pagePatternBuilder.BuildHeading(pattern, values);

        this.SetPageType(WebPageTypes.GameHub);
        this.SetGame(hub.Game.Slug, hub.Game.Identifier);
        Metadata.Title = pagePatternBuilder.BuildTitle(pattern, values);
        Metadata.Description = pagePatternBuilder.BuildDescription(pattern, values);
        Metadata.CanonicalPath = GameHubPaths.Hub(hub.Game.Slug);
        Metadata.IndexState = IndexState.Indexable;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(hub.Game.Name, null),
        ];
        Metadata.ContentModifiedAtUtc = NewestInstant(hub);
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
    }

    /// <summary>The first index of the game that is counted in points and has a page, or null.</summary>
    private async Task<GameHubIndexReadModel?> ReadIndexAsync(GameHubReadModel hub, CancellationToken cancellationToken)
    {
        var first = hub.Indexes.FirstOrDefault(index => index.Value is not null && index.Slug != options.Value.MarketCapitalisationIndexSlug);
        return first is null || await indexPageQuery.GetAsync(first.Slug, cancellationToken) is not { } page || page.IndexState == IndexState.Hidden ? null : first;
    }

    /// <summary>The picture of a category is that of its item with the highest listed value, or of any item when none of those read is in it.</summary>
    private async Task<IReadOnlyList<GameHubCategoryCard>> BuildCategoriesAsync(GameHubReadModel hub, CancellationToken cancellationToken)
    {
        var items = await marketMapQuery.GetAsync(GameSlug, options.Value.CategoryPictureCandidateCount, cancellationToken);
        var cards = (await GameHubCategories.LinkableAsync(hub, indexStates, cancellationToken))
            .Select(category => new GameHubCategoryCard(
                category.Name,
                GameHubPaths.Category(GameSlug, category.Path),
                items.FirstOrDefault(item => item.ImageSourceUrl is not null && IsWithin(item.CategoryPath, category.Path))?.ImageSourceUrl
                    ?? hub.Categories.FirstOrDefault(candidate => candidate.ImageSourceUrl is not null && IsWithin(candidate.Path, category.Path))?.ImageSourceUrl))
            .ToList();
        if (options.Value.GamesWithCases.Contains(GameSlug, StringComparer.Ordinal))
        {
            var pictures = hub.NewestContainers.Select(container => container.ImageSourceUrl).Where(picture => picture is not null).ToList();
            cards.Add(new GameHubCategoryCard(text["CasesCard"].Value, GameHubPaths.Cases(GameSlug), pictures.FirstOrDefault()));
            cards.Add(new GameHubCategoryCard(text["CollectionsCard"].Value, GameHubPaths.Collections(GameSlug), pictures.LastOrDefault()));
        }

        return cards;
    }

    private static bool IsWithin(string? path, string categoryPath) =>
        path is not null && (path == categoryPath || path.StartsWith(categoryPath + "/", StringComparison.Ordinal));

    /// <summary>The newest instant any figure of the page was calculated at, or null when the page has no figure.</summary>
    private static DateTime? NewestInstant(GameHubReadModel hub) =>
        hub.Gainers.Concat(hub.Losers).Select(mover => (DateTime?)mover.Price.ObservedAtUtc)
            .Append(hub.CapitalisationSeries.Count > 0
                ? hub.CapitalisationSeries[^1].Date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
                : null)
            .Max();
}
