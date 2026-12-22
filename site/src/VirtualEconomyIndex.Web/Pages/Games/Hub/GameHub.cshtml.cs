using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Items.Item;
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
    IndexChartDataFactory chartDataFactory,
    IMarketMapQuery marketMapQuery,
    MarketMapBuilder marketMapBuilder,
    IPageIndexStateResolver indexStates,
    IPageSectionLoader<GameHubContext> sectionLoader,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IDisplayFormatter formatter,
    IStringLocalizer<GameHubModel> text,
    IOptions<GameHubOptions> options) : PublicPageModel
{
    private const string ParagraphSeparator = "\n\n";

    public string Heading { get; private set; } = string.Empty;

    public string GameSlug { get; private set; } = string.Empty;

    public IReadOnlyList<GameHubTile> Tiles { get; private set; } = [];

    /// <summary>The chart of the hub's first index, or null when no index of the game has a visible page.</summary>
    public GameHubIndexStage? Chart { get; private set; }

    /// <summary>The market map, or null while too few items have a price.</summary>
    public MarketMapModel? MarketMap { get; private set; }

    public IReadOnlyList<BudgetItem> BudgetItems { get; private set; } = [];

    public IReadOnlyList<GameHubMoverReadModel> Gainers { get; private set; } = [];

    public IReadOnlyList<GameHubMoverReadModel> Losers { get; private set; } = [];

    public IReadOnlyList<GameHubContainerReadModel> NewestContainers { get; private set; } = [];

    public IReadOnlyList<GameHubCategoryCard> Categories { get; private set; } = [];

    public IReadOnlyList<RenderedPageSection> Sections { get; private set; } = [];

    public IReadOnlyList<string> IntroductionParagraphs { get; private set; } = [];

    public string AllItemsPath { get; private set; } = string.Empty;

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
        var chartIndex = await ReadChartIndexAsync(hub, cancellationToken);

        Tiles = BuildTiles(hub, listEntry);
        Chart = chartIndex is null ? null : await BuildChartAsync(chartIndex, chartRange, cancellationToken);
        var items = await marketMapQuery.GetAsync(hub.Game.Slug, options.Value.MarketItemReadCount, cancellationToken);
        MarketMap = marketMapBuilder.BuildMap(hub.Game.Slug, items, chartRange, isRangeChosen: range is not null);
        BudgetItems = marketMapBuilder.BuildBudget(items);
        Gainers = SelectMovers(hub.Gainers, []);
        Losers = SelectMovers(hub.Losers, Gainers);
        NewestContainers = hub.NewestContainers.Where(container => container.ImageSourceUrl is not null).Take(options.Value.CardCount).ToList();
        Categories = BuildCategories(hub, await GameHubCategories.LinkableAsync(hub, indexStates, cancellationToken), items);
        Sections = await sectionLoader.LoadAsync(new GameHubContext(hub), cancellationToken);
        AllItemsPath = GameHubPaths.AllItems(hub.Game.Slug);
        IntroductionParagraphs = text["Introduction", hub.Game.Name, Categories.Count.ToString(CultureInfo.InvariantCulture)].Value
            .ReplaceLineEndings("\n")
            .Split(ParagraphSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        FillMetadata(hub, listEntry, chartIndex);
        return Page();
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
        Heading = pagePatternBuilder.BuildHeading(PagePatternType.GameHub, values);

        this.SetPageType(WebPageTypes.GameHub);
        this.SetGame(hub.Game.Slug, hub.Game.Identifier);
        Metadata.Title = pagePatternBuilder.BuildTitle(PagePatternType.GameHub, values);
        Metadata.Description = pagePatternBuilder.BuildDescription(PagePatternType.GameHub, values);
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
                text["ItemsTrackedLabel"].Value,
                formatter.FormatCount(listEntry.ItemCount, CountContext.Tile),
                FullValue: formatter.FormatCount(listEntry.ItemCount, CountContext.Table)));
        }

        return tiles;
    }

    /// <summary>One card per item with a picture, by the size of the move.</summary>
    private List<GameHubMoverReadModel> SelectMovers(IReadOnlyList<GameHubMoverReadModel> movers, IReadOnlyList<GameHubMoverReadModel> shown) =>
        movers
            .Where(mover => mover.ImageSourceUrl is not null)
            .ExceptBy(shown.Select(mover => mover.ItemIdentifier), mover => mover.ItemIdentifier)
            .DistinctBy(mover => mover.ItemIdentifier)
            .Take(options.Value.CardCount)
            .ToList();

    /// <summary>The picture of a category is that of its item with the highest listed value.</summary>
    private List<GameHubCategoryCard> BuildCategories(
        GameHubReadModel hub, IReadOnlyList<GameHubCategoryReadModel> linkable, IReadOnlyList<MarketMapItemReadModel> items)
    {
        var slug = hub.Game.Slug;
        var cards = linkable
            .Select(category => new GameHubCategoryCard(
                category.Name,
                GameHubPaths.Category(slug, category.Path),
                text[category.ItemCount == 1 ? "ItemCountOne" : "ItemCount", formatter.FormatCount(category.ItemCount, CountContext.Table)].Value,
                items.FirstOrDefault(item => item.ImageSourceUrl is not null && IsWithin(item.CategoryPath, category.Path))?.ImageSourceUrl))
            .ToList();
        cards.Add(new GameHubCategoryCard(
            text["CasesCard"].Value, GameHubPaths.Cases(slug), null, hub.NewestContainers.FirstOrDefault(container => container.ImageSourceUrl is not null)?.ImageSourceUrl));
        cards.Add(new GameHubCategoryCard(
            text["CollectionsCard"].Value, GameHubPaths.Collections(slug), null, hub.NewestContainers.LastOrDefault(container => container.ImageSourceUrl is not null)?.ImageSourceUrl));
        return cards;
    }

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
