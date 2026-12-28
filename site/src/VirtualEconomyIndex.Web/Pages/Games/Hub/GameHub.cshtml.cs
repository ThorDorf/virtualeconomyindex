using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ColourWall;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.GamesMenu;
using VirtualEconomyIndex.Web.Pages.Indexes;
using VirtualEconomyIndex.Web.Pages.Indexes.Index;
using VirtualEconomyIndex.Web.Pages.ColourWalls;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Pages.Items.Item;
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
/// The start page of a game, <c>/{game}/</c> (task WEB-017): what a set of its best gear costs, what moved
/// this week, how to gain, the items every player knows, and what only this game has. The host of the sections of other features.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.GameHub)]
public sealed class GameHubModel(
    IGameHubQuery gameHubQuery,
    IGameListQuery gameListQuery,
    IIndexPageQuery indexPageQuery,
    IMarketMapQuery marketMapQuery,
    IndexChartDataFactory chartDataFactory,
    IndexPageBodyBuilder indexBodyBuilder,
    GearSetReader gearSetReader,
    GameFaces gameFaces,
    GameHubItemReader itemReader,
    MoneyReader moneyReader,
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
    IOptions<GameHubOptions> options) : PublicPageModel
{
    /// <summary>The whole heading, such as "Counter-Strike 2 skin prices".</summary>
    public string Heading { get; private set; } = string.Empty;

    public string GameSlug { get; private set; } = string.Empty;

    /// <summary>The short name that chooses the wording of the game.</summary>
    public string GameShortName { get; private set; } = string.Empty;

    /// <summary>The set of items that stands for the game, at the top of the page; null for a game without one.</summary>
    public IndexStage? Stage { get; private set; }

    /// <summary>The other sets of the game.</summary>
    public IReadOnlyList<GearSet> MoreSets { get; private set; } = [];

    /// <summary>The number of items as text, or null while the game is not released.</summary>
    public string? ItemCountText { get; private set; }

    public string AllItemsPath => GameHubPaths.AllItems(GameSlug);

    public IReadOnlyList<GameHubItem> KnownItems { get; private set; } = [];

    /// <summary>How a player can gain in this game today, or null.</summary>
    public MoneyList? Money { get; private set; }

    /// <summary>The categories that are chosen by picture.</summary>
    public IReadOnlyList<GameHubCategoryCard> Categories { get; private set; } = [];

    /// <summary>The other categories, by name; empty for most games.</summary>
    public IReadOnlyList<GameHubCategoryCard> MoreCategories { get; private set; } = [];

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

    public async Task<IActionResult> OnGetAsync(string gameSlug, string? range, CancellationToken cancellationToken)
    {
        if (!ItemPageContextFactory.TryParseRange(range, out var chartRange))
        {
            return NotFound();
        }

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
        if (listEntry is not null)
        {
            ItemCountText = formatter.FormatCount(listEntry.ItemCount, CountContext.Table);
        }

        var sets = (await gearSetReader.ReadAsync(cancellationToken)).Where(set => set.GameSlug == GameSlug).ToList();
        if (sets.Find(gearSetReader.IsLeading) is { } leading)
        {
            Stage = await BuildStageAsync(leading, chartRange, cancellationToken);
            sets.Remove(leading);
        }

        MoreSets = sets;
        KnownItems = await itemReader.ReadKnownAsync(GameSlug, cancellationToken);
        Money = await moneyReader.ReadAsync(GameSlug, hub.Game.Name, options.Value.MoneyCount, cancellationToken);
        Moves = await itemReader.ReadMovesAsync(GameSlug, cancellationToken);
        MoversPath = await indexStates.ResolveAsync(MoversPaths.Gainers(GameSlug), cancellationToken) == IndexState.Hidden ? null : MoversPaths.Gainers(GameSlug);

        var categories = await BuildCategoriesAsync(hub, cancellationToken);
        Categories = [.. categories.Take(options.Value.CategoryPictureCount)];
        MoreCategories = [.. categories.Skip(options.Value.CategoryPictureCount)];

        ColourWall = await colourWalls.ReadForGameAsync(GameSlug, cancellationToken);
        RouteMap = await routeMaps.BuildForGameAsync(GameSlug, cancellationToken);
        var sections = await sectionLoader.LoadAsync(new GameHubContext(hub), cancellationToken);
        Sections = [.. sections.Where(section => !GameHubMoreBuilder.IsListOfPages(section))];
        More = await moreBuilder.BuildAsync(
            hub, sections, Moves is null ? MoversPath : null, index: null, KnownItems.Count > 0 ? KnownItems[^1].ImageKey : null, cancellationToken);
        var star = (await gameFaces.GetAsync(cancellationToken)).GetValueOrDefault(GameSlug)?.Showpiece;
        Metadata.OpenGraph.Card = new PageShareCard(
            Heading,
            KnownItems.Select(item => new PageShareCardTile(item.ImageKey, item.CardPriceText)).Prepend(new PageShareCardTile(ItemDrawing.RealPicture(star?.ImageSourceUrl), star is null ? null : formatter.FormatCardPrice(star.Price, star.CurrencyCode))));
        return Page();
    }

    private async Task<IndexStage?> BuildStageAsync(GearSet set, ChartRange range, CancellationToken cancellationToken)
    {
        if (await indexPageQuery.GetAsync(set.Slug, cancellationToken) is not { } page)
        {
            return null;
        }

        var chart = await chartDataFactory.CreateAsync(
            page.Index.Identifier, set.Slug, page.Index.Name, range, indexBodyBuilder.UnitOf(set.Slug), cancellationToken);
        var stage = indexBodyBuilder.BuildIndexStage(page, chart, [], []);
        return stage with
        {
            Choices = [.. stage.Choices.Select(choice => choice with { Url = choice.Url.Replace(set.Url, HomeModel.GameHubPath(GameSlug), StringComparison.Ordinal) })],
            Host = new IndexStageHost(Heading, ItemCountText is null ? null : text["ItemCount", ItemCountText].Value, set.Url),
        };
    }

    /// <summary>A number at the end of the name of a game does not start the next row.</summary>
    private static string WithNumberInRow(string gameName) =>
        gameName.LastIndexOf(' ') is var space and >= 0 && char.IsAsciiDigit(gameName[^1])
            ? gameName[..space] + '\u00A0' + gameName[(space + 1)..]
            : gameName;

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
        Heading = pagePatternBuilder.BuildHeading(pattern, values).Replace(hub.Game.Name, WithNumberInRow(hub.Game.Name), StringComparison.Ordinal);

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

    /// <summary>The picture of a category is that of its item with the highest listed value, or of any item when none of those read is in it.</summary>
    private async Task<IReadOnlyList<GameHubCategoryCard>> BuildCategoriesAsync(GameHubReadModel hub, CancellationToken cancellationToken)
    {
        var items = await marketMapQuery.GetAsync(GameSlug, options.Value.CategoryPictureCandidateCount, cancellationToken);
        var cards = (await GameHubCategories.LinkableAsync(hub, indexStates, cancellationToken))
            .Select(category => new GameHubCategoryCard(
                category.Name,
                GameHubPaths.Category(GameSlug, category.Path),
                items.FirstOrDefault(item => item.ImageSourceUrl is not null && IsWithin(item.CategoryPath, category.Path))?.ImageSourceUrl
                    ?? hub.Categories.FirstOrDefault(candidate => candidate.ImageSourceUrl is not null && IsWithin(candidate.Path, category.Path))?.ImageSourceUrl,
                category.ItemCount))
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
