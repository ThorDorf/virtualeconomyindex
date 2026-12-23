using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Home;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Tests.Pages.Tools;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Home.Shell;

public sealed class HomeModelTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);

    private static readonly GameListEntryReadModel CounterStrike = new(7, "cs2", "Counter-Strike 2", "CS2", 1200);

    [Fact]
    public async Task The_page_fills_the_metadata_of_the_home_row()
    {
        var model = CreateModel(out _);

        var result = await model.OnGetAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal("finished:Title", model.Metadata.Title);
        Assert.Equal("Description", model.Metadata.Description);
        Assert.Equal("Heading", model.Heading);
        Assert.Equal("/", model.Metadata.CanonicalPath);
        Assert.Equal(IndexState.Indexable, model.Metadata.IndexState);
        Assert.Equal(["home", "prices:all"], model.Metadata.CacheTags.Order(StringComparer.Ordinal).ToList());
        Assert.Empty(model.Metadata.Breadcrumb);
        Assert.Equal(["Organization", "WebSite"], model.Metadata.StructuredData.Select(node => node["@type"]!.GetValue<string>()).ToList());
        Assert.Equal(WebPageTypes.Home, model.ViewData[LayoutViewDataKeys.PageType]);
    }

    [Fact]
    public async Task A_game_without_a_hub_is_not_listed_but_still_reaches_the_section_host()
    {
        var model = CreateModel(out var loader, gameHubPaths: []);

        await model.OnGetAsync(CancellationToken.None);

        Assert.Empty(model.Games);
        Assert.Equal([CounterStrike], loader.ReceivedContext!.Games);
    }

    [Fact]
    public async Task The_context_holds_the_released_games_and_reaches_the_section_host()
    {
        var model = CreateModel(out var loader);

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal([CounterStrike], model.Games);
        Assert.Equal([CounterStrike], loader.ReceivedContext!.Games);
    }

    [Fact]
    public async Task The_tools_are_the_first_six_of_the_game_in_catalogue_order_linked_by_their_path()
    {
        var descriptors = Enumerable.Range(1, 8).Select(number => new FakeToolDescriptor("cs2", $"tool-{number}", order: number)).ToList();
        descriptors.Add(new FakeToolDescriptor("rust", "other-game-tool", order: 0));
        var model = CreateModel(out _, descriptors: descriptors);

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(
            ["/cs2/tools/tool-1/", "/cs2/tools/tool-2/", "/cs2/tools/tool-3/", "/cs2/tools/tool-4/", "/cs2/tools/tool-5/", "/cs2/tools/tool-6/"],
            model.Tools.Select(tool => tool.Path).ToList());
        Assert.All(model.Tools, tool => Assert.Equal("Title", tool.Title));
    }

    [Fact]
    public async Task The_tool_count_and_game_come_from_the_options()
    {
        var descriptors = new[] { new FakeToolDescriptor("cs2", "a"), new FakeToolDescriptor("rust", "b"), new FakeToolDescriptor("rust", "c") };
        var model = CreateModel(out _, descriptors: descriptors, options: new HomeShellOptions { ToolsGameSlug = "rust", ToolLinkCount = 1 });

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(["/rust/tools/b/"], model.Tools.Select(tool => tool.Path).ToList());
    }

    [Fact]
    public async Task The_articles_are_the_three_newest_by_publication_date()
    {
        var articles = new[]
        {
            Article("oldest", new DateOnly(2026, 1, 1)),
            Article("newest", new DateOnly(2026, 6, 1)),
            Article("second", new DateOnly(2026, 5, 1)),
            Article("fourth", new DateOnly(2026, 2, 1)),
            Article("third", new DateOnly(2026, 4, 1)),
        };
        var contentService = new FakeContentDocumentService(articles);
        var model = CreateModel(out _, contentService: contentService);

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(["/learn/newest/", "/learn/second/", "/learn/third/"], model.Articles.Select(article => article.Content.Url).ToList());
        Assert.Equal(ContentType.Article, contentService.RequestedType);
        Assert.Equal(1, contentService.RequestedPage);
    }

    [Fact]
    public async Task No_article_is_listed_while_the_article_pages_are_not_served()
    {
        var model = CreateModel(out _, contentService: new FakeContentDocumentService(Article("newest", new DateOnly(2026, 6, 1))), articlesServed: false);

        await model.OnGetAsync(CancellationToken.None);

        Assert.Empty(model.Articles);
    }

    [Fact]
    public async Task A_market_value_of_zero_is_not_shown()
    {
        var overview = HomePageSamples.Overview([]);
        var model = CreateModel(out _, overview: overview with { Games = [overview.Games[0] with { LatestListedCapitalisation = 0m }] });

        await model.OnGetAsync(CancellationToken.None);

        Assert.Null(model.MarketGame);
    }

    [Fact]
    public async Task With_no_article_and_no_tool_the_page_is_still_found_and_both_lists_are_empty()
    {
        var model = CreateModel(out _, descriptors: []);

        var result = await model.OnGetAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Empty(model.Tools);
        Assert.Empty(model.Articles);
    }

    [Fact]
    public async Task With_no_released_game_the_page_is_still_found()
    {
        var model = CreateModel(out var loader, games: []);

        var result = await model.OnGetAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Empty(model.Games);
        Assert.Empty(loader.ReceivedContext!.Games);
    }

    [Fact]
    public async Task The_item_of_the_day_has_a_colourful_picture_and_the_next_day_brings_another_one()
    {
        var topItems = Enumerable.Range(1, 8).Select(rank => HomePageSamples.TopItem(rank, hasImage: rank != 2)).ToList();
        var model = CreateModel(out _, overview: HomePageSamples.Overview(topItems), options: new HomeShellOptions { ValuableItemCount = 3 });

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal([1, 3, 4], model.ValuableItems.Select(item => item.Rank).ToList());
        Assert.InRange(model.ItemOfTheDay!.Rank, 3, 4);
        var nextDay = CreateModel(out _, overview: HomePageSamples.Overview(topItems), now: Now.AddDays(1));
        await nextDay.OnGetAsync(CancellationToken.None);
        Assert.InRange(nextDay.ItemOfTheDay!.Rank, 3, 4);
        Assert.NotEqual(model.ItemOfTheDay.ItemSlug, nextDay.ItemOfTheDay.ItemSlug);
        Assert.Equal("/cs2/all-items/", model.AllItemsPath);
        Assert.Equal(3, model.FeaturedIndexPoints.Count);
    }

    [Fact]
    public async Task Before_the_first_snapshot_the_market_parts_are_empty()
    {
        var model = CreateModel(out _, gameHubPaths: []);

        await model.OnGetAsync(CancellationToken.None);

        Assert.Null(model.ItemOfTheDay);
        Assert.Empty(model.ValuableItems);
        Assert.Null(model.MarketGame);
        Assert.Null(model.FeaturedIndex);
        Assert.Empty(model.FeaturedIndexPoints);
        Assert.Null(model.AllItemsPath);
    }

    [Fact]
    public async Task With_several_games_each_stands_on_its_showpiece_in_its_own_currency()
    {
        var runeScape = CounterStrike with { GameIdentifier = 20, Slug = "osrs", Name = "Old School RuneScape", ShortName = "OSRS", NativeCurrencyCode = "OSRS_GP" };
        var model = CreateModel(
            out _,
            games: [CounterStrike, runeScape],
            gameHubPaths: ["/cs2/", "/osrs/"],
            showpieces: [Showpiece("cs2", "AWP | Dragon Lore", 9500m, "USD"), Showpiece("osrs", "Twisted bow", 1_612_000_000m, "OSRS_GP"), Showpiece("hidden", "Nothing", 1m, "USD")]);

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(["Counter-Strike 2", "Old School RuneScape"], model.GameTiles.Select(tile => tile.Name));
        Assert.Equal(["AWP | Dragon Lore", "Twisted bow"], model.GameTiles.Select(tile => tile.Note));
        Assert.Equal("/osrs/", model.GameTiles[1].Url);
        Assert.Contains("1.61B", model.GameTiles[1].ValueText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task One_game_alone_gets_no_row_of_games()
    {
        var model = CreateModel(out _, showpieces: [Showpiece("cs2", "AWP | Dragon Lore", 9500m, "USD")]);

        await model.OnGetAsync(CancellationToken.None);

        Assert.Empty(model.GameTiles);
    }

    private static GameShowpieceReadModel Showpiece(string gameSlug, string name, decimal price, string currency) =>
        new(gameSlug, name, "showpiece", null, true, price, currency, Now.UtcDateTime, []);

    private static ContentSummary Article(string slug, DateOnly publishedOn) =>
        new($"Title {slug}", $"Description {slug}", $"/learn/{slug}/", null, null, publishedOn, publishedOn);

    private static HomeModel CreateModel(
        out FakeSectionLoader loader,
        IReadOnlyList<GameListEntryReadModel>? games = null,
        IReadOnlyList<IToolDescriptor>? descriptors = null,
        FakeContentDocumentService? contentService = null,
        HomeShellOptions? options = null,
        string[]? gameHubPaths = null,
        HomePageReadModel? overview = null,
        DateTimeOffset? now = null,
        bool articlesServed = true,
        IReadOnlyList<GameShowpieceReadModel>? showpieces = null)
    {
        loader = new FakeSectionLoader();
        var model = new HomeModel(
            new FakeGameListQuery((games ?? [CounterStrike]).ToArray()),
            new FakeHomePageQuery(overview),
            new FakeNavigationService([new FakeGameHubNavigationEntryProvider(gameHubPaths ?? ["/cs2/"]), .. articlesServed ? [new FakeArticleHubNavigationEntryProvider()] : Array.Empty<INavigationEntryProvider>()]),
            contentService ?? new FakeContentDocumentService(),
            new ToolCatalogue(descriptors ?? [new FakeToolDescriptor("cs2", "sample-tool")]),
            loader,
            new FakePagePatternBuilder(),
            new FakeOrganizationNodeBuilder(),
            new KeyLocalizerFactory(),
            new KeyLocalizer<HomeModel>(),
            Options.Create(options ?? new HomeShellOptions()),
            new FakePriceHistoryQuery(),
            new FakeTimeProvider(now ?? Now),
            new FakePictureColour(),
            new FakeGameShowpieceQuery(showpieces ?? []),
            new FakeEditorialShowcaseBuilder(),
            DisplayFormatterFactory.Create());
        model.PageContext = new PageContext
        {
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
        };
        return model;
    }
}
