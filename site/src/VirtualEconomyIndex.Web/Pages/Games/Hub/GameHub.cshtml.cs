using VirtualEconomyIndex.Web.Components.GamesMenu;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.ColourWall;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemDeck;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Components.ItemShowroom;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Components.TradingCardBinder;
using VirtualEconomyIndex.Web.Components.TradingCardFan;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.ColourWalls;
using VirtualEconomyIndex.Web.Pages.ItemLists.List;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Movers.List;
using VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;
using VirtualEconomyIndex.Web.Pages.RouteMaps;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>
/// The game hub <c>/{game}/</c> (task WEB-017; product specification section 3.2, sections 1, 2, 3 and 10) and the host of
/// the remaining sections.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.GameHub)]
public sealed class GameHubModel(
    IGameHubQuery gameHubQuery,
    IGameListQuery gameListQuery,
    IIndexPageQuery indexPageQuery,
    IItemListQuery itemListQuery,
    IMostValuableItemQuery mostValuableItemQuery,
    IGameShowpieceQuery gameShowpieceQuery,
    IndexChartDataFactory chartDataFactory,
    IMarketMapQuery marketMapQuery,
    MarketMapBuilder marketMapBuilder,
    GameDeckBuilder deckBuilder,
    GameHubMoreBuilder moreBuilder,
    ColourWallReader colourWalls,
    ICategoryShowpieceQuery showpieceQuery,
    RouteMapBuilder routeMaps,
    IPageIndexStateResolver indexStates,
    IPageSectionLoader<GameHubContext> sectionLoader,
    HigherOrLowerGames playableGames,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IDisplayFormatter formatter,
    IItemPictureColour pictureColour,
    TradingCardFactory tradingCards,
    PriceConfirmationRule confirmationRule,
    ICategoryHighlightsQuery categoryHighlightsQuery,
    IStringLocalizer<GameHubModel> text,
    IOptions<GameHubOptions> options,
    IOptions<MoversListOptions> moversOptions,
    IOptions<GameShowpieceQueryOptions> showpieceOptions,
    IOptions<GamesMenuOptions> gamesMenuOptions,
    ItemPriceListShowroomBuilder showroomBuilder) : PublicPageModel
{
    private const char NoBreakSpace = '\u00A0';

    /// <summary>The colour of the price game for a game without pictures.</summary>
    private const int PlayTint = 7;

    public string Heading { get; private set; } = string.Empty;

    public string GameSlug { get; private set; } = string.Empty;

    public IReadOnlyList<GameHubTile> Tiles { get; private set; } = [];

    /// <summary>The chart of the hub's first index, or null when no index of the game has a visible page.</summary>
    public GameHubIndexStage? Chart { get; private set; }

    /// <summary>The market map, or null while too few items have a price.</summary>
    public MarketMapModel? MarketMap { get; private set; }

    /// <summary>The wall of items that are a colour, or null for a game without one.</summary>
    public ColourWallContent? ColourWall { get; private set; }

    /// <summary>The best trip between the markets of the game, or null for a game without a map or a day without one.</summary>
    public RouteMapPageModel? RouteMap { get; private set; }

    /// <summary>The budget row, or null while too few items have a price.</summary>
    public BudgetRow? Budget { get; private set; }

    /// <summary>The picture of the "Surprise me" stage: an item of the game, or the drawing that stands for the game.</summary>
    public string? SurpriseImageKey { get; private set; }

    public IReadOnlyList<GameHubMoverReadModel> Gainers { get; private set; } = [];

    public IReadOnlyList<GameHubMoverReadModel> Losers { get; private set; } = [];

    public IReadOnlyList<GameHubContainerReadModel> NewestContainers { get; private set; } = [];

    /// <summary>The opening of a game without an index: the item that rose most this week, or the one that stands for the game when nothing rose. Null when the game has an index or no price.</summary>
    public StageContent? Stage { get; private set; }

    /// <summary>The items that open the page side by side; null for a game with too few real pictures.</summary>
    public ItemDeckContent? Deck { get; private set; }

    /// <summary>Whether the page shows one thing after its opening and names the rest in <see cref="More"/>.</summary>
    public bool IsShort { get; private set; }

    /// <summary>The other pages of the game, as one row; empty when there is nothing but a random item to lead to.</summary>
    public IReadOnlyList<GameHubMoreTile> More { get; private set; } = [];

    /// <summary>The famous items that open the hub in place of <see cref="Stage"/>; usually null.</summary>
    public ItemShowroomContent? Showroom { get; private set; }

    /// <summary>The items that rose most this week, after the one on the stage.</summary>
    public IReadOnlyList<ItemGraphTileContent> RisingItems { get; private set; } = [];

    /// <summary>The same as drawn cards, in place of <see cref="RisingItems"/>.</summary>
    public IReadOnlyList<TradingCardPocket> RisingCards { get; private set; } = [];

    public string RisingItemsPeriod { get; private set; } = string.Empty;

    /// <summary>The short name that chooses the wording of the game.</summary>
    public string GameShortName { get; private set; } = string.Empty;

    /// <summary>The background colour of the category cards and of the items without a picture.</summary>
    public string Tint { get; private set; } = string.Empty;

    /// <summary>"Market today" is left out with fewer numbers.</summary>
    public int MarketTileMinimumCount => options.Value.MarketTileMinimumCount;

    /// <summary>This many categories are cards; the others are named in one list.</summary>
    /// <summary>The cards that name their dearest item, in a game that is configured for it.</summary>
    private int? showpieceCount;

    public int CategoryCardCount => showpieceCount ?? options.Value.CategoryCardCount;

    /// <summary>The heading over <see cref="Categories"/>.</summary>
    public string CategoriesHeading { get; private set; } = string.Empty;

    public IReadOnlyList<GameHubCategoryCard> Categories { get; private set; } = [];

    /// <summary>The most valuable cards of the categories shown as tiles, by the path of the category page. Empty for a game without drawn cards.</summary>
    public IReadOnlyDictionary<string, GameHubCategoryFan> CategoryFans { get; private set; } = new Dictionary<string, GameHubCategoryFan>();

    /// <summary>The categories of a card game that hold no cards, such as booster boxes; they have a section of their own above the sets.</summary>
    public IReadOnlyList<GameHubCategoryCard> SealedProductKinds { get; private set; } = [];

    public IReadOnlyList<RenderedPageSection> Sections { get; private set; } = [];

    public string SourceMethodologyPath => options.Value.SourceMethodologyPath;

    /// <summary>The price game with the items of this hub, or null while it has no round.</summary>
    public StageContent? PricePlay { get; private set; }

    /// <summary>The full list of the day's rises, or null while it is hidden.</summary>
    public string? MoversPath { get; private set; }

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

        // Only pictures of the items themselves are shown, never a drawing of ours.
        hub = hub with
        {
            Gainers = [.. hub.Gainers.Select(WithRealPicture)],
            Losers = [.. hub.Losers.Select(WithRealPicture)],
            Categories = [.. hub.Categories.Select(category => category with { ImageSourceUrl = ItemDrawing.RealPicture(category.ImageSourceUrl) })],
        };
        GameSlug = hub.Game.Slug;
        var games = await gameListQuery.GetAsync(cancellationToken);
        var listEntry = games.Games.FirstOrDefault(game => game.GameIdentifier == hub.Game.Identifier);
        var chartIndex = await ReadChartIndexAsync(hub, cancellationToken);

        var shortName = listEntry?.ShortName ?? hub.Game.Name;
        Tiles = BuildTiles(hub, listEntry);
        Chart = chartIndex is null ? null : await BuildChartAsync(chartIndex, chartRange, cancellationToken);
        var items = await marketMapQuery.GetAsync(hub.Game.Slug, options.Value.MarketItemReadCount, cancellationToken);
        items = [.. items.Select(item => item with { ImageSourceUrl = ItemDrawing.RealPicture(item.ImageSourceUrl) })];
        FillMetadata(hub, listEntry, chartIndex);

        // The name of the game stays in one row; a number at its end does not start the next.
        Showroom = await showroomBuilder.BuildAsync(
            hub.Game.Slug,
            new StageContent(
                string.Empty,
                Kind: Heading.Replace(hub.Game.Name, hub.Game.Name.Replace(' ', NoBreakSpace), StringComparison.Ordinal),
                Trail: [.. Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path))]),
            cancellationToken);
        if (Showroom is not null)
        {
            // Only these few items have pictures, so a map or a row of pictures would show them once more.
            items = [];
        }

        var ranked = options.Value.GamesWithoutListedQuantity.Contains(hub.Game.Slug, StringComparer.Ordinal) ? [] : items;
        MarketMap = marketMapBuilder.BuildMap(hub.Game.Slug, ranked, chartRange, isRangeChosen: range is not null, shortName);
        ColourWall = await colourWalls.ReadForGameAsync(hub.Game.Slug, cancellationToken);
        RouteMap = await routeMaps.BuildForGameAsync(hub.Game.Slug, cancellationToken);
        Budget = marketMapBuilder.BuildBudget(hub.Game.Slug, ranked);
        SurpriseImageKey = items.Where(item => pictureColour.HasClearColour(item.ImageSourceUrl)).Select(item => item.ImageSourceUrl).Skip(options.Value.SurprisePictureRank - 1).FirstOrDefault()
            ?? ItemDrawing.RealPicture(gamesMenuOptions.Value.Games.GetValueOrDefault(hub.Game.Slug)?.ImageKey);
        Gainers = SelectMovers(hub.Gainers, []);
        Losers = SelectMovers(hub.Losers, Gainers);
        Gainers = Gainers.Count < options.Value.MoverMinimumItemCount ? [] : Gainers;
        Losers = Losers.Count < options.Value.MoverMinimumItemCount ? [] : Losers;
        NewestContainers = hub.NewestContainers.Where(container => container.ImageSourceUrl is not null).Take(options.Value.CardCount).ToList();
        var categories = await GameHubCategories.LinkableAsync(hub, indexStates, cancellationToken);
        Categories = BuildCategories(hub, shortName, categories, items);
        CategoryFans = await BuildCategoryFansAsync(hub.Game.Slug, categories, cancellationToken);
        SealedProductKinds = [.. Categories.Where(category => CategoryFans.TryGetValue(category.Path, out var fan) && fan.Cards.Count == 0)];
        Categories = [.. Categories.Except(SealedProductKinds)];
        if (CategoryFans.Count == 0 && Categories.All(category => category.ImageKey is null))
        {
            Categories = await AddTopItemsAsync(hub.Game.Slug, Categories, cancellationToken);
        }

        CategoriesHeading = text.ForGame("CategoriesHeading", shortName);
        Sections = await sectionLoader.LoadAsync(new GameHubContext(hub), cancellationToken);

        var play = (await playableGames.GetPlayableAsync(cancellationToken)).FirstOrDefault(game => game.GameSlug == hub.Game.Slug);
        var playPicture = items.FirstOrDefault(item => !string.IsNullOrWhiteSpace(item.ImageSourceUrl))?.ImageSourceUrl;
        PricePlay = play is null ? null : new StageContent(
            text["GameTitle"].Value,
            Lead: text["GameLead"].Value,
            ImageKey: playPicture,
            Tint: playPicture is null ? PlayTint : pictureColour.GetHueStep(playPicture),
            ActionText: text["GameAction"].Value,
            ActionUrl: play.Path);
        MoversPath = await indexStates.ResolveAsync(MoversPaths.Gainers(hub.Game.Slug), cancellationToken) == IndexState.Hidden ? null : MoversPaths.Gainers(hub.Game.Slug);
        GameShortName = shortName;
        if (RouteMap is not null)
        {
            RouteMap = RouteMap with
            {
                Map = RouteMap.Map with
                {
                    PageHeading = Heading,
                    PageLead = StageLead(shortName, listEntry?.ItemCount),
                    Trail = Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path)).ToList(),
                },
            };
        }

        Tint = ItemTintColour.AttributeValue(pictureColour.GetHueStep(null, hub.Game.Slug));
        if (hub.Indexes.Count == 0)
        {
            await FillRisingItemsAsync(hub.Game, shortName, listEntry?.ItemCount, cancellationToken);
            Stage = await BuildCardStageAsync(hub.Game, shortName, listEntry?.ItemCount, cancellationToken) ?? Stage;
        }
        else
        {
            Stage = await BuildShowpieceStageAsync(hub.Game, shortName, listEntry?.ItemCount, cancellationToken);
        }

        // A map of the markets, drawn cards or a wall of colours already show the game itself.
        if (Showroom is null && RouteMap is null && Stage?.Cards is null)
        {
            Deck = await deckBuilder.BuildAsync(
                hub, HeadingWithNumber(hub.Game.Name), [.. Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path))], listEntry?.ItemCount, GameHubPaths.AllItems(hub.Game.Slug), cancellationToken);
        }

        if (RouteMap is null && Stage?.Cards is null)
        {
            await ShortenAsync(hub, cancellationToken);
        }

        return Page();
    }

    /// <summary>
    /// One thing after the opening, not ten: what only this game has, or else its map and its budget row. Everything with an
    /// address of its own becomes a tile in one row, so nothing is lost and nobody has to scroll past it.
    /// </summary>
    private async Task ShortenAsync(GameHubReadModel hub, CancellationToken cancellationToken)
    {
        IsShort = true;
        var hasPriceBrackets = Sections.Any(section => section.Model is IReadOnlyList<ItemGraphTileContent>);
        More = await moreBuilder.BuildAsync(hub, Sections, MoversPath, Chart, PricePlay is null ? null : SurpriseImageKey, PricePlay is not null, cancellationToken);
        Sections = [.. Sections.Where(section => !GameHubMoreBuilder.IsListOfPages(section))];
        if (ColourWall is not null || Sections.Count > 0)
        {
            MarketMap = null;
        }

        // The pages by budget answer the same question better.
        if (MarketMap is null || hasPriceBrackets)
        {
            Budget = null;
        }

        RisingItems = Deck is null ? [.. RisingItems.Take(options.Value.CardCount)] : [];
        Gainers = [];
        Losers = [];
        NewestContainers = [];
        MoversPath = null;
        Chart = null;
    }

    /// <summary>The items that rose most this week open the hub of a game without an index: the first on the stage, the others below it.</summary>
    private async Task FillRisingItemsAsync(GameHubGameReadModel game, string shortName, int? itemCount, CancellationToken cancellationToken)
    {
        var minimumPrice = options.Value.RisingItemMinimumPrices.GetValueOrDefault(game.Slug, 1);
        var isFromMovers = options.Value.RisingItemsFromMovers.Contains(game.Slug, StringComparer.Ordinal)
            || moversOptions.Value.RulesOf(game.Slug).SteadyPrices is not null;
        var list = await itemListQuery.GetAsync(
            game.Slug,
            null,
            new ItemListFilter(
                null,
                minimumPrice,
                null,
                OnlyWeeklyGainers: isFromMovers),
            ItemListSort.Change7DaysDescending,
            new PagedRequest(1, options.Value.RisingItemCount + 1 + options.Value.RisingItemSpareCount),
            cancellationToken);
        var rising = (list?.Items ?? [])
            .Where(item => item is { ReferencePrice: not null, ChangePercent7Days: > 0m }
                && (isFromMovers || item.ChangePercent7Days <= options.Value.RisingItemMaximumChangePercent))
            .Take(options.Value.RisingItemCount + 1)
            .Select(item => item with { ImageSourceUrl = ItemDrawing.RealPicture(item.ImageSourceUrl) })
            .ToList();
        // The famous item of the game opens its page: everybody who plays it knows the picture and has an idea of the price.
        var hasFamousItem = showpieceOptions.Value.ItemSlugs.ContainsKey(game.Slug);
        Stage = hasFamousItem || rising.Count == 0 ? await BuildShowpieceStageAsync(game, shortName, itemCount, cancellationToken) : null;
        if (rising.Count == 0)
        {
            return;
        }

        var isFirstOnStage = Stage is null;
        var first = rising[0];
        Stage ??= new StageContent(
            Heading,
            Lead: StageLead(shortName, itemCount),
            ImageKey: string.IsNullOrWhiteSpace(first.ImageSourceUrl) ? null : first.ImageSourceUrl,
            ImageAlternativeText: first.Name,
            Tint: pictureColour.GetHueStep(first.ImageSourceUrl, game.Slug),
            Number: formatter.FormatPrice(first.ReferencePrice!.Amount),
            ChangePercent: first.ChangePercent7Days,
            ChangeWindow: text["StageWindow"].Value,
            Note: text["StageNote", first.Name].Value,
            UpdatedAt: new DateTimeOffset(DateTime.SpecifyKind(first.ReferencePrice.ObservedAtUtc, DateTimeKind.Utc)),
            Points: first.Sparkline.Select(point => new ChartPoint(point.Date, point.Value)).ToList(),
            PointFormat: formatter.PageNumberFormat,
            ActionText: text.ForGame("StageAction", shortName),
            ActionUrl: ItemPageBodyBuilder.ItemPath(game.Slug, first.Slug),
            Trail: Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path)).ToList());
        RisingItemsPeriod = text["RisingItemsPeriod", formatter.FormatPrice(minimumPrice)].Value;
        if (tradingCards.DrawsCardsOf(game.Slug))
        {
            RisingCards = rising
                .Select(item => (Item: item, Card: tradingCards.Create(
                    game.Slug, item.AttributesJson, item.Sparkline.Select(point => point.Value).ToList(), ItemPageBodyBuilder.ItemPath(game.Slug, item.Slug), item.Name, item.ImageSourceUrl)))
                .Where(entry => entry.Card is not null)
                .Take(options.Value.RisingCardCount)
                .Select(entry => new TradingCardPocket(entry.Card!, entry.Item.ReferencePrice!.Amount, entry.Item.ChangePercent7Days, Label: entry.Card!.PictureName))
                .ToList();
        }

        // The first one is on the stage, unless a showroom, the map or the famous item of the game opens the page.
        RisingItems = RisingCards.Count > 0 ? [] : rising.Skip(Showroom is null && RouteMap is null && isFirstOnStage ? 1 : 0)
            .Take(options.Value.RisingItemCount)
            .Select(item => new ItemGraphTileContent(
                item.Name,
                ItemPageBodyBuilder.ItemPath(game.Slug, item.Slug),
                item.ImageSourceUrl,
                pictureColour.GetHueStep(item.ImageSourceUrl, game.Slug),
                item.ReferencePrice!.Amount,
                item.ChangePercent7Days,
                item.Sparkline.Select(point => point.Value).ToList()))
            .ToList();
        RisingItems = RisingItems.Count < options.Value.MoverMinimumItemCount ? [] : RisingItems;
    }

    private async Task<StageContent?> BuildShowpieceStageAsync(GameHubGameReadModel game, string shortName, int? itemCount, CancellationToken cancellationToken)
    {
        var showpiece = (await gameShowpieceQuery.GetAsync(cancellationToken)).FirstOrDefault(candidate => candidate.GameSlug == game.Slug);
        showpiece = showpiece is null ? null : showpiece with { ImageSourceUrl = ItemDrawing.RealPicture(showpiece.ImageSourceUrl) };
        return showpiece is null
            ? null
            : new StageContent(
                Heading,
                Lead: StageLead(shortName, itemCount),
                ImageKey: string.IsNullOrWhiteSpace(showpiece.ImageSourceUrl) ? null : showpiece.ImageSourceUrl,
                ImageAlternativeText: showpiece.ItemName,
                Tint: pictureColour.GetHueStep(showpiece.ImageSourceUrl, game.Slug),
                Number: formatter.FormatPrice(showpiece.Price, showpiece.CurrencyCode),
                Note: showpiece.ItemName,
                UpdatedAt: new DateTimeOffset(showpiece.CalculatedAtUtc),
                Points: showpiece.Closes.Select(close => new ChartPoint(close.Date, close.Value)).ToList(),
                PointFormat: formatter.PageNumberFormat,
                ActionText: showpiece.IsItemPageServed ? text.ForGame("StageAction", shortName) : null,
                ActionUrl: showpiece.IsItemPageServed ? ItemPageBodyBuilder.ItemPath(game.Slug, showpiece.ItemSlug) : null,
                Trail: Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path)).ToList());
    }

    /// <summary>A number at the end of the name of the game does not start the next row.</summary>
    private string HeadingWithNumber(string gameName) =>
        gameName.LastIndexOf(' ') is var space and >= 0 && char.IsAsciiDigit(gameName[^1])
            ? Heading.Replace(gameName, gameName[..space] + NoBreakSpace + gameName[(space + 1)..], StringComparison.Ordinal)
            : Heading;

    private static GameHubMoverReadModel WithRealPicture(GameHubMoverReadModel mover) =>
        mover with { ImageSourceUrl = ItemDrawing.RealPicture(mover.ImageSourceUrl) };

    private string? StageLead(string shortName, int? itemCount) =>
        itemCount is { } count ? text.ForGame("StageLead", shortName, formatter.FormatCount(count, CountContext.Table)) : null;

    /// <summary>The most valuable cards of the game, held as a fan, with the price and the line of the first; null for a game without drawn cards.</summary>
    private async Task<StageContent?> BuildCardStageAsync(GameHubGameReadModel game, string shortName, int? itemCount, CancellationToken cancellationToken)
    {
        if (!tradingCards.DrawsCardsOf(game.Slug))
        {
            return null;
        }

        // One odd sale can multiply the price of a rare card, and such a card does not open the page.
        // Sealed products are no cards and can cost more than any, so more items are read than cards are shown.
        var list = await itemListQuery.GetAsync(
            game.Slug, null, new ItemListFilter(null, null, null), ItemListSort.PriceDescending, new PagedRequest(1, options.Value.MarketItemReadCount), cancellationToken);
        var cards = (list?.Items ?? [])
            .Where(item => item.ReferencePrice is not null
                && Math.Abs(item.ChangePercent30Days ?? 0m) <= options.Value.RisingItemMaximumChangePercent
                && !confirmationRule.HasJump([.. item.Sparkline.Select(point => point.Value), item.ReferencePrice.Amount]))
            .Select(item => (Item: item, Card: tradingCards.Create(
                game.Slug, item.AttributesJson, item.Sparkline.Select(point => point.Value).ToList(), ItemPageBodyBuilder.ItemPath(game.Slug, item.Slug), item.Name, item.ImageSourceUrl)))
            .Where(entry => entry.Card is not null)
            .Take(TradingCardFanViewComponent.MaximumCardCount)
            .ToList();
        if (cards.Count == 0)
        {
            return null;
        }

        var first = cards[0].Item;
        return new StageContent(
            Heading,
            Lead: StageLead(shortName, itemCount),
            Tint: cards[0].Card!.Look.Hue,
            Number: formatter.FormatPrice(first.ReferencePrice!.Amount),
            ChangePercent: first.ChangePercent30Days,
            ChangeWindow: text["StageWindow30Days"].Value,
            Note: first.Name,
            UpdatedAt: new DateTimeOffset(DateTime.SpecifyKind(first.ReferencePrice.ObservedAtUtc, DateTimeKind.Utc)),
            Points: first.Sparkline.Select(point => new ChartPoint(point.Date, point.Value)).ToList(),
            PointFormat: StageNumberFormat.Dollars,
            ActionText: text.ForGame("StageAction", shortName),
            ActionUrl: ItemPageBodyBuilder.ItemPath(game.Slug, first.Slug),
            Trail: Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path)).ToList(),
            Cards: cards.Select(entry => entry.Card! with { PriceText = formatter.FormatPrice(entry.Item.ReferencePrice!.Amount) }).ToList());
    }

    private async Task<IReadOnlyDictionary<string, GameHubCategoryFan>> BuildCategoryFansAsync(
        string gameSlug, IReadOnlyList<GameHubCategoryReadModel> categories, CancellationToken cancellationToken)
    {
        if (!tradingCards.DrawsCardsOf(gameSlug))
        {
            return new Dictionary<string, GameHubCategoryFan>();
        }

        var highlights = await categoryHighlightsQuery.GetAsync(
            gameSlug, categories.Take(CategoryCardCount * 2).Select(category => category.Path).ToList(), options.Value.CategoryFanCardCount, cancellationToken);
        return highlights.ToDictionary(
            category => GameHubPaths.Category(gameSlug, category.Key),
            category => new GameHubCategoryFan(
                category.Value.Select(item => tradingCards.Create(gameSlug, item.AttributesJson, [], itemName: item.Name, imageSourceUrl: item.ImageSourceUrl)).OfType<TradingCardContent>().ToList(),
                text["CategoryTopPrice", formatter.FormatShortPrice(category.Value[0].Price)].Value),
            StringComparer.Ordinal);
    }

    /// <summary>The colour of a mover: that of its picture, else that of the game.</summary>
    public int? TintOf(GameHubMoverReadModel mover)
    {
        ArgumentNullException.ThrowIfNull(mover);
        return pictureColour.GetHueStep(mover.ImageSourceUrl, GameSlug);
    }

    private void FillMetadata(GameHubReadModel hub, GameListEntryReadModel? listEntry, IndexPageReadModel? chartIndex)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["gameTag"] = listEntry?.ShortName ?? hub.Game.Name,
            ["gameName"] = hub.Game.Name,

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
        Metadata.ContentModifiedAtUtc = NewestInstant(hub, chartIndex);
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
    }

    /// <summary>The first index of the hub that is counted in points, or null when it has no visible page.</summary>
    private async Task<IndexPageReadModel?> ReadChartIndexAsync(GameHubReadModel hub, CancellationToken cancellationToken)
    {
        var first = PointIndexes(hub).FirstOrDefault();
        if (first is null)
        {
            return null;
        }

        // The hub read model has neither the identifier nor the base of an index; the index page read model has both.
        var index = await indexPageQuery.GetAsync(first.Slug, cancellationToken);
        return index is null || index.IndexState == IndexState.Hidden ? null : index;
    }

    private async Task<GameHubIndexStage> BuildChartAsync(IndexPageReadModel page, ChartRange range, CancellationToken cancellationToken)
    {
        var index = page.Index;
        var data = await chartDataFactory.CreateAsync(index.Identifier, index.Slug, index.Name, range, ChartUnit.IndexPoints, cancellationToken);
        return new GameHubIndexStage(
            Title: index.Name,
            Data: data,
            BaseStatement: text["BaseStatement", formatter.FormatIndexValue(index.BaseValue), FormatDate(index.BaseDate)].Value,
            Path: $"/indexes/{index.Slug}/",
            ValueText: index.CurrentValue is { } value ? formatter.FormatIndexValue(value) : null,
            ChangePercent: RangeChange(data.Points));
    }

    /// <summary>The change from the first to the last day of the line, or null without a line.</summary>
    private static decimal? RangeChange(IReadOnlyList<ChartPoint> points) =>
        points.Count >= SvgChartRenderer.MinimumPoints && points[0].Value > 0m
            ? (points[^1].Value - points[0].Value) / points[0].Value * 100m
            : null;

    private List<GameHubTile> BuildTiles(GameHubReadModel hub, GameListEntryReadModel? listEntry)
    {
        var tiles = new List<GameHubTile>();
        // A value of zero means that nothing has been counted yet.
        if (hub.CapitalisationSeries is [.., { ListedValue: > 0 } newest])
        {
            tiles.Add(new GameHubTile(
                text["MarketCapitalisationLabel"].Value,
                formatter.FormatMarketValue(newest.ListedValue),
                FullValue: formatter.FormatPrice(newest.ListedValue),
                MethodologyPath: options.Value.MarketCapitalisationMethodologyPath,
                Note: text["DailyCloseNote", FormatDate(newest.Date)].Value));
        }

        tiles.AddRange(PointIndexes(hub).Select(index => new GameHubTile(
            index.Name,
            index.Value is { } value ? formatter.FormatIndexValue(value) : string.Empty,
            ChangePercent: index.ChangePercent,
            MethodologyPath: options.Value.IndexMethodologyPath,
            Note: index.ChangePercent is null ? null : text["SincePreviousClose"].Value)));

        if (listEntry is not null)
        {
            tiles.Add(new GameHubTile(
                text.ForGame("ItemsTrackedLabel", listEntry.ShortName),
                formatter.FormatCount(listEntry.ItemCount, CountContext.Tile),
                FullValue: formatter.FormatCount(listEntry.ItemCount, CountContext.Table)));
        }

        return tiles;
    }

    /// <summary>One card per item, items with a picture first; the order of the largest move is kept within both.</summary>
    private List<GameHubMoverReadModel> SelectMovers(IReadOnlyList<GameHubMoverReadModel> movers, IReadOnlyList<GameHubMoverReadModel> shown) =>
        movers
            .ExceptBy(shown.Select(mover => mover.ItemIdentifier), mover => mover.ItemIdentifier)
            .DistinctBy(mover => mover.ItemIdentifier)
            .OrderBy(mover => string.IsNullOrWhiteSpace(mover.ImageSourceUrl))
            .Take(options.Value.CardCount)
            .ToList();

    /// <summary>The picture of a category is that of its item with the highest listed value, or of any item when none of the map is in it.</summary>
    private List<GameHubCategoryCard> BuildCategories(
        GameHubReadModel hub, string shortName, IReadOnlyList<GameHubCategoryReadModel> linkable, IReadOnlyList<MarketMapItemReadModel> items)
    {
        var slug = hub.Game.Slug;
        var cards = linkable
            .Select(category => new GameHubCategoryCard(
                category.Name,
                GameHubPaths.Category(slug, category.Path),
                text.ForGame(category.ItemCount == 1 ? "ItemCountOne" : "ItemCount", shortName, formatter.FormatCount(category.ItemCount, CountContext.Table)),
                items.FirstOrDefault(item => item.ImageSourceUrl is not null && IsWithin(item.CategoryPath, category.Path))?.ImageSourceUrl
                    ?? hub.Categories.FirstOrDefault(candidate => candidate.ImageSourceUrl is not null && IsWithin(candidate.Path, category.Path))?.ImageSourceUrl))
            .ToList();
        if (options.Value.GamesWithCases.Contains(slug, StringComparer.Ordinal))
        {
            cards.Add(new GameHubCategoryCard(
                text["CasesCard"].Value, GameHubPaths.Cases(slug), null, hub.NewestContainers.FirstOrDefault(container => container.ImageSourceUrl is not null)?.ImageSourceUrl));
            cards.Add(new GameHubCategoryCard(
                text["CollectionsCard"].Value, GameHubPaths.Collections(slug), null, hub.NewestContainers.LastOrDefault(container => container.ImageSourceUrl is not null)?.ImageSourceUrl));
        }

        return cards;
    }

    /// <summary>A category without a picture shows its most valuable item instead, without the name of the category at its end.</summary>
    private async Task<IReadOnlyList<GameHubCategoryCard>> AddTopItemsAsync(string gameSlug, IReadOnlyList<GameHubCategoryCard> categories, CancellationToken cancellationToken)
    {
        // Where an exchange counts trades, an item has to be traded: a joke offer is then not the showpiece of its category.
        if (options.Value.ShowpieceMinimumTradedDays.TryGetValue(gameSlug, out var minimumTradedDays))
        {
            var showpieces = (await showpieceQuery.GetAsync(gameSlug, minimumTradedDays, cancellationToken))
                .ToDictionary(entry => GameHubPaths.Category(gameSlug, entry.CategoryPath), StringComparer.Ordinal);

            // The dearest come first, and the categories without a traded item are folded away.
            var priced = categories.Count(category => showpieces.ContainsKey(category.Path));
            showpieceCount = priced == 0 ? null : Math.Min(priced, options.Value.ShowpieceCategoryCount);
            return [.. categories
                .OrderByDescending(category => showpieces.GetValueOrDefault(category.Path)?.Price ?? 0m)
                .Select(category => showpieces.TryGetValue(category.Path, out var showpiece)
                    ? WithTopItem(category, showpiece.Name, formatter.FormatMarketValue(showpiece.Price))
                    : category)];
        }

        var topItems = (await mostValuableItemQuery.GetAsync(gameSlug, cancellationToken))
            .ToDictionary(entry => GameHubPaths.Category(gameSlug, entry.Key), entry => entry.Value, StringComparer.Ordinal);
        return [.. categories.Select(category => topItems.TryGetValue(category.Path, out var top)
            ? WithTopItem(category, top.Name, formatter.FormatShortPrice(top.Price))
            : category)];
    }

    private static GameHubCategoryCard WithTopItem(GameHubCategoryCard category, string itemName, string priceText) =>
        category with { TopItemName = ItemListPageModelBase.TileNameOf(itemName, category.Name), TopItemPriceText = priceText };

    private static bool IsWithin(string? path, string categoryPath) =>
        path is not null && (path == categoryPath || path.StartsWith(categoryPath + "/", StringComparison.Ordinal));

    private IEnumerable<GameHubIndexReadModel> PointIndexes(GameHubReadModel hub) =>
        hub.Indexes.Where(index => !string.Equals(index.Slug, options.Value.MarketCapitalisationIndexSlug, StringComparison.Ordinal));

    /// <summary>The newest instant any figure of the page was calculated at, or null when the page has no figure.</summary>
    private static DateTime? NewestInstant(GameHubReadModel hub, IndexPageReadModel? chartIndex)
    {
        var instants = hub.Gainers.Concat(hub.Losers).Select(mover => (DateTime?)mover.Price.ObservedAtUtc)
            .Append(chartIndex?.Index.CurrentValueAtUtc)
            .Append(hub.CapitalisationSeries.Count > 0
                ? hub.CapitalisationSeries[^1].Date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
                : null);
        return instants.Max();
    }

    private string FormatDate(DateOnly date) =>
        formatter.FormatDate(new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));
}
