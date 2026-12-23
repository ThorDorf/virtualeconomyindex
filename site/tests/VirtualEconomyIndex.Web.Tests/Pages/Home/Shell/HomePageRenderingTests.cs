using System.Net;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Home;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Tools;

namespace VirtualEconomyIndex.Web.Tests.Pages.Home.Shell;

/// <summary>The home page rendered by the real Web host with fake queries and no database (WEB-008 acceptance).</summary>
public sealed class HomePageRenderingTests
{
    private static readonly GameListEntryReadModel CounterStrike = new(7, "cs2", "Counter-Strike 2", "CS2", 1200);

    [Fact]
    public async Task The_page_lists_the_game_the_tools_and_the_articles_in_order()
    {
        var descriptors = Enumerable.Range(1, 8).Select(number => new FakeToolDescriptor("cs2", $"tool-{number}", order: number)).ToArray();
        var articles = new[]
        {
            Article("one", new DateOnly(2026, 3, 1)),
            Article("two", new DateOnly(2026, 4, 1)),
            Article("three", new DateOnly(2026, 5, 1)),
            Article("four", new DateOnly(2026, 6, 1)),
        };
        using var host = new Host(new FakeGameListQuery(CounterStrike), new FakeContentDocumentService(articles), descriptors, "/cs2/");

        var document = await host.GetAsync("/");

        Assert.Equal("The index of virtual economies.", Assert.Single(document.QuerySelectorAll("h1")).TextContent.Trim());
        Assert.Equal(["Games", "Tools", "Latest articles"], document.QuerySelectorAll("main h2").Select(heading => heading.TextContent).ToList());
        Assert.Equal("/cs2/", document.QuerySelector("#games-heading ~ ul a")!.GetAttribute("href"));
        Assert.Equal(6, document.QuerySelectorAll("#tools-heading ~ ul a").Length);
        Assert.Equal(
            ["/learn/four/", "/learn/three/", "/learn/two/"],
            document.QuerySelectorAll("#articles-heading ~ ul a").Select(link => link.GetAttribute("href")).ToList());
        Assert.Equal("Virtual Economy Index: Virtual Item Prices and Indexes", document.Title);
        Assert.Empty(document.QuerySelectorAll("nav[aria-label='Breadcrumb'], [aria-label='Breadcrumb']"));
    }

    [Fact]
    public async Task The_json_ld_graph_holds_one_organization_and_one_website_and_no_breadcrumb_list()
    {
        using var host = new Host(new FakeGameListQuery(CounterStrike), new FakeContentDocumentService(), [], "/cs2/");

        var document = await host.GetAsync("/");

        var script = Assert.Single(document.QuerySelectorAll("script[type='application/ld+json']"));
        var graph = System.Text.Json.JsonElement.Parse(script.TextContent).GetProperty("@graph");
        var types = graph.EnumerateArray().Select(node => node.GetProperty("@type").GetString()).ToList();
        Assert.Equal(1, types.Count(type => type == "Organization"));
        Assert.Equal(1, types.Count(type => type == "WebSite"));
        Assert.DoesNotContain("BreadcrumbList", types);
    }

    [Fact]
    public async Task With_no_article_and_no_tool_the_page_answers_200_and_has_no_empty_section()
    {
        using var host = new Host(new FakeGameListQuery(CounterStrike), new FakeContentDocumentService(), [], "/cs2/");

        var document = await host.GetAsync("/");

        Assert.Equal(["Games"], document.QuerySelectorAll("main h2").Select(heading => heading.TextContent).ToList());
        Assert.Empty(document.QuerySelectorAll("section:not(:has(*))"));
        foreach (var section in document.QuerySelectorAll("main section"))
        {
            Assert.NotEmpty(section.QuerySelectorAll("a"));
        }
    }

    [Fact]
    public async Task While_the_game_hub_is_not_built_the_game_is_not_linked_and_the_games_section_is_omitted()
    {
        using var host = new Host(new FakeGameListQuery(CounterStrike), new FakeContentDocumentService(), []);

        var document = await host.GetAsync("/");

        Assert.Empty(document.QuerySelectorAll("main a[href='/cs2/']"));
        Assert.Null(document.QuerySelector("#games-heading"));
    }

    [Fact]
    public async Task With_no_released_game_the_games_section_is_omitted()
    {
        using var host = new Host(new FakeGameListQuery(), new FakeContentDocumentService(), []);

        var document = await host.GetAsync("/");

        Assert.Empty(document.QuerySelectorAll("main h2"));
        Assert.Single(document.QuerySelectorAll("h1"));
    }

    [Fact]
    public async Task With_market_data_the_page_shows_the_items_the_figures_the_chart_and_the_movers()
    {
        var topItems = Enumerable.Range(1, 11).Select(rank => HomePageSamples.TopItem(rank)).ToList();
        using var host = new Host(new FakeGameListQuery(CounterStrike), new FakeContentDocumentService(), []) { Overview = HomePageSamples.Overview(topItems) };

        var document = await host.GetAsync("/");

        var opening = document.QuerySelector("[data-stage]")!;
        Assert.Equal("The index of virtual economies.", opening.QuerySelector("h1")!.TextContent.Trim());
        Assert.Equal("high", Assert.Single(opening.QuerySelectorAll("img")).GetAttribute("fetchpriority"));
        Assert.StartsWith("/cs2/items/item-", opening.QuerySelector("a.item-stage__button")!.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Empty(opening.QuerySelectorAll(".stage-graph"));
        Assert.Equal(6, document.QuerySelectorAll("#valuable-heading ~ ul .item-card").Length);
        Assert.Equal("/cs2/items/item-1/field-tested/", document.QuerySelector("#gainers-heading ~ ul a")!.GetAttribute("href"));
        Assert.Equal("Field-Tested", document.QuerySelector("#gainers-heading ~ ul .item-card__note")!.TextContent.Trim());
        Assert.Single(document.QuerySelectorAll("#losers-heading ~ ul a"));
        var index = document.QuerySelectorAll("[data-stage]")[1];
        Assert.Equal("VEI CS2 100", index.QuerySelector("h2")!.TextContent.Trim());
        Assert.NotNull(index.QuerySelector(".stage-graph"));
        Assert.Equal("/indexes/cs2-100/", index.QuerySelector("a.item-stage__button")!.GetAttribute("href"));
        Assert.Equal("/play/higher-or-lower/", document.QuerySelectorAll("[data-stage]")[2].QuerySelector("a")!.GetAttribute("href"));
        Assert.Equal("/cs2/surprise-me/", document.QuerySelectorAll("[data-stage]")[3].QuerySelector("a")!.GetAttribute("href"));
        Assert.Empty(document.QuerySelectorAll("main [style]"));
    }

    [Fact]
    public async Task Several_games_stand_right_below_the_opening_and_the_menus_name_them()
    {
        var runeScape = new GameListEntryReadModel(20, "osrs", "Old School RuneScape", "OSRS", 4000);
        using var host = new Host(new FakeGameListQuery(CounterStrike, runeScape), new FakeContentDocumentService(), [], "/cs2/", "/osrs/")
        {
            Showpieces =
            [
                new("cs2", "AWP | Dragon Lore", "awp-dragon-lore", null, true, 9500m, "USD", DateTime.UnixEpoch, []),
                new("osrs", "Twisted bow", "twisted-bow", "object:bow-orange", true, 1500m, "USD", DateTime.UnixEpoch, []),
            ],
        };

        var document = await host.GetAsync("/");

        var tiles = document.QuerySelectorAll("#games-heading ~ ul .item-graph-tile");
        Assert.Equal(["/cs2/", "/osrs/"], tiles.Select(tile => tile.GetAttribute("href")));
        Assert.Equal("Old School RuneScape", tiles[1].QuerySelector("h3")!.TextContent);
        Assert.Contains("Twisted bow", tiles[1].TextContent, StringComparison.Ordinal);
        Assert.Equal("/images/objects/bow-orange-256.webp", tiles[1].QuerySelector("img")!.GetAttribute("src"));
        Assert.Equal(["/cs2/", "/osrs/"], document.QuerySelector(".site-footer__list")!.QuerySelectorAll("a").Select(link => link.GetAttribute("href")));
    }

    private static ContentSummary Article(string slug, DateOnly publishedOn) =>
        new($"Title {slug}", $"Description {slug}", $"/learn/{slug}/", null, null, publishedOn, publishedOn);

    private sealed class Host : IDisposable
    {
        private readonly HostingWebApplicationFactory baseFactory = new();
        private readonly WebApplicationFactory<Program> factory;

        public Host(IGameListQuery gameListQuery, IContentDocumentService contentDocumentService, IReadOnlyList<IToolDescriptor> descriptors, params string[] gameHubPaths)
        {
            factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IGameListQuery>();
                services.AddScoped(_ => gameListQuery);
                services.RemoveAll<IHomePageQuery>();
                services.AddScoped<IHomePageQuery>(_ => new FakeHomePageQuery(Overview));
                services.RemoveAll<IPriceHistoryQuery>();
                services.AddScoped<IPriceHistoryQuery, FakePriceHistoryQuery>();
                services.RemoveAll<IGameShowpieceQuery>();
                services.AddScoped<IGameShowpieceQuery>(_ => new FakeGameShowpieceQuery(Showpieces));
                services.RemoveAll<IEditorialShowcaseBuilder>();
                services.AddScoped<IEditorialShowcaseBuilder, FakeEditorialShowcaseBuilder>();
                services.RemoveAll<IContentDocumentService>();
                services.AddScoped(_ => contentDocumentService);
                services.RemoveAll<IToolDescriptor>();
                foreach (var descriptor in descriptors)
                {
                    services.AddSingleton(descriptor);
                }

                services.AddScoped<INavigationEntryProvider>(_ => new FakeGameHubNavigationEntryProvider(gameHubPaths));
                services.AddScoped<INavigationEntryProvider, FakeArticleHubNavigationEntryProvider>();
            }));
        }

        /// <summary>The market data of the page; <c>null</c> answers an empty market.</summary>
        public HomePageReadModel? Overview { get; init; }

        public IReadOnlyList<GameShowpieceReadModel> Showpieces { get; init; } = [];

        public async Task<IDocument> GetAsync(string path)
        {
            using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
            using var response = await client.GetAsync(new Uri(path, UriKind.Relative));
            var html = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"GET {path} returned {(int)response.StatusCode}: {html}");
            return await new HtmlParser().ParseDocumentAsync(html);
        }

        public void Dispose()
        {
            factory.Dispose();
            baseFactory.Dispose();
        }
    }
}
