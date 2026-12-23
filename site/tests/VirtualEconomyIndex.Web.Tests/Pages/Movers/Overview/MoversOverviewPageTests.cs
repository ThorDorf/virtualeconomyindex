using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Pages.Movers.Overview;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;
using VirtualEconomyIndex.Web.Tests.Seo.Routing;

namespace VirtualEconomyIndex.Web.Tests.Pages.Movers.Overview;

/// <summary><c>/movers/</c> in the real host with fixed lists instead of the database.</summary>
public sealed class MoversOverviewPageTests : IDisposable
{
    private const string PagePath = "/movers/";
    private static readonly DateTime CalculatedAtUtc = new(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);

    private readonly HostingWebApplicationFactory baseFactory = new();
    private readonly WebApplicationFactory<Program> factory;
    private readonly FakeOverviewQuery query = new();

    public MoversOverviewPageTests()
    {
        factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddScoped<IMoversOverviewQuery>(_ => query);
            services.AddScoped<IPageIndexStateResolver>(_ => new FakeResolver());
            services.AddScoped<IGameShowpieceQuery, NoShowpieces>();
            services.AddScoped<IGameListQuery>(_ => new FakeGameListQuery { Slugs = { "cs2", "osrs" } });
        }));
    }

    public void Dispose()
    {
        factory.Dispose();
        baseFactory.Dispose();
    }

    [Fact]
    public async Task Every_game_shows_its_moves_in_its_own_currency_and_links_only_to_lists_that_are_served()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri(PagePath, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, PagePath, "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        var main = document.QuerySelector("main")!;
        Assert.Equal("What moved today", document.QuerySelector("h1")!.TextContent.Trim());
        Assert.InRange(document.QuerySelector("meta[name='description']")!.GetAttribute("content")!.Length, 120, 155);
        Assert.Contains(main.QuerySelectorAll("h2"), heading => heading.TextContent.Trim() == "Counter-Strike 2");
        Assert.Contains(main.QuerySelectorAll("h2"), heading => heading.TextContent.Trim() == "Old School RuneScape");
        Assert.Contains("12,000", main.TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("$12,000", main.TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("Standard", main.TextContent, StringComparison.Ordinal);

        var links = main.QuerySelectorAll("a").Select(link => link.GetAttribute("href")).ToList();
        Assert.Contains("/cs2/movers/gainers/?window=7-days", links);
        Assert.Contains("Up most this week", main.QuerySelector("#movers-cs2")!.TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("/osrs/movers/gainers/", links);
        Assert.Contains("/osrs/", links);
        Assert.Contains("/cs2/cases/fracture-case/", links);
        Assert.Contains(links, link => link!.StartsWith("/osrs/items/abyssal-whip-1/", StringComparison.Ordinal));
        Assert.Equal([PagePath], await SitemapPathsAsync());

        // Old School RuneScape has enough moves for a wall of tiles, Counter-Strike 2 shows cards.
        Assert.Equal(11, main.QuerySelectorAll("#movers-osrs .market-map__tile[data-change-step='-3']").Length);
        Assert.Contains("Change in 24 hours", main.QuerySelector("#movers-osrs .market-map__caption")!.TextContent, StringComparison.Ordinal);
        Assert.Null(main.QuerySelector("#movers-cs2 .market-map"));
        Assert.Contains("Abyssal whip 11 (Charged)", main.QuerySelector("#movers-osrs .market-map")!.TextContent, StringComparison.Ordinal);

        // The list for search engines holds what the page shows.
        var structuredData = string.Concat(document.QuerySelectorAll("script[type='application/ld+json']").Select(script => script.TextContent));
        Assert.Contains("Abyssal whip 11 (Charged)", structuredData, StringComparison.Ordinal);
        Assert.Contains("Fracture Case", structuredData, StringComparison.Ordinal);
        Assert.Equal(["#movers-cs2", "#movers-osrs"], main.QuerySelectorAll(".choice-control a").Select(link => link.GetAttribute("href")));
    }

    [Fact]
    public async Task Without_a_move_the_page_says_so_and_is_not_indexable_or_in_the_sitemap()
    {
        query.Overview = new MoversOverviewReadModel([], null);
        using var client = factory.CreateClient();
        var document = new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri(PagePath, UriKind.Relative)));

        Assert.Equal("noindex, follow", document.QuerySelector("meta[name='robots']")!.GetAttribute("content"));
        Assert.Equal(["/cs2/", "/osrs/"], document.QuerySelectorAll("main .item-graph-tile").Select(tile => tile.GetAttribute("href")));
        Assert.Empty(await SitemapPathsAsync());
    }

    [Theory]
    [InlineData("7-days", "week")]
    [InlineData("30-days", "month")]
    public async Task When_no_game_moved_in_a_day_the_page_names_the_longer_window(string windowKey, string period)
    {
        query.Overview = query.Overview with { Games = [query.Overview.Games[0] with { WindowKey = windowKey }] };
        using var client = factory.CreateClient();
        var document = new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri(PagePath, UriKind.Relative)));

        Assert.Equal("What moved this " + period, document.QuerySelector("h1")!.TextContent.Trim());
        Assert.StartsWith("What moved this " + period, document.Title, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("index, follow, max-image-preview:large", document.QuerySelector("meta[name='robots']")!.GetAttribute("content"));
    }

    private async Task<List<string>> SitemapPathsAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var source = scope.ServiceProvider.GetServices<IStaticSitemapPathSource>().OfType<MoversOverviewSitemapPathSource>().Single();
        var paths = new List<string>();
        await foreach (var url in source.GetUrlsAsync(CancellationToken.None))
        {
            paths.Add(url.Path);
        }

        return paths;
    }

    private sealed class FakeOverviewQuery : IMoversOverviewQuery
    {
        public MoversOverviewReadModel Overview { get; set; } = new(
            [
                new("cs2", "Counter-Strike 2", null, MoversWindowKeys.Days7, [new("Fracture Case", "fracture-case", "Standard", "standard", null, 1.25m, 12.5m, "/cs2/cases/fracture-case/")], [], []),
                new(
                    "osrs",
                    "Old School RuneScape",
                    "OSRSCOINS",
                    MoversWindowKeys.Hours24,
                    [],
                    [Whip(1)],
                    [.. Enumerable.Range(1, 11).Select(Whip)]),
            ],
            CalculatedAtUtc);

        private static MoversOverviewItemReadModel Whip(int number) =>
            new($"Abyssal whip {number}", $"abyssal-whip-{number}", number == 11 ? "Charged" : "Standard", number == 11 ? "charged" : "standard", null, 12000m, -20m, null);

        public Task<MoversOverviewReadModel> GetAsync(int itemsPerDirection, int wallItemCount, CancellationToken cancellationToken) => Task.FromResult(Overview);
    }

    private sealed class NoShowpieces : IGameShowpieceQuery
    {
        public Task<IReadOnlyList<GameShowpieceReadModel>> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<GameShowpieceReadModel>>([]);
    }

    private sealed class FakeResolver : IPageIndexStateResolver
    {
        public Task<IndexState> ResolveAsync(string urlPath, CancellationToken cancellationToken) =>
            Task.FromResult(urlPath.StartsWith("/osrs/movers/", StringComparison.Ordinal) ? IndexState.Hidden : IndexState.Indexable);
    }
}
