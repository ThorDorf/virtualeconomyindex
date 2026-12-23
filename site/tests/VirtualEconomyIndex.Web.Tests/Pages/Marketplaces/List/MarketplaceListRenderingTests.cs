using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Fees;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Seo.Routing;

namespace VirtualEconomyIndex.Web.Tests.Pages.Marketplaces.List;

/// <summary>The marketplace list rendered by the real Web host with fake queries and no database (task WEB-035).</summary>
public sealed class MarketplaceListRenderingTests
{
    [Fact]
    public async Task Only_served_profiles_are_linked_and_unconfirmed_fees_show_no_number()
    {
        var names = await GetRowsAsync("/marketplaces/", Entry(1, "Alpha", 2m, false), Entry(2, "Beta", 5m, true));

        Assert.Equal(["Alpha", "Beta"], names.Select(row => row.Name));
        Assert.Equal([null, "/marketplaces/beta/"], names.Select(row => row.Path));
        Assert.Equal([false, true], names.Select(row => row.SellerFee.Contains('%')));
    }

    [Fact]
    public async Task Sorting_by_seller_fee_puts_unconfirmed_fees_last()
    {
        var rows = await GetRowsAsync(
            "/marketplaces/?sort=seller-fee&direction=ascending",
            Entry(1, "Alpha", 1m, false),
            Entry(2, "Beta", 12m, true),
            Entry(3, "Gamma", 2m, true));

        Assert.Equal(["Gamma", "Beta", "Alpha"], rows.Select(row => row.Name));
    }

    [Fact]
    public async Task Every_game_has_a_tile_and_each_with_several_marketplaces_shows_who_is_cheapest()
    {
        var document = await GetDocumentAsync(
            "/marketplaces/",
            [
                new GameMarketplacesReadModel("cs2", "Counter-Strike 2", [Place(1, "Alpha", 3_000, 0.25m), Place(2, "Beta", 1_000, 0.75m)]),
                new GameMarketplacesReadModel("osrs", "Old School RuneScape", [Place(3, "Grand Exchange", 4_358, 1m)]),
                new GameMarketplacesReadModel("rust", "Rust", [Place(2, "Beta", 40, 0.4m), Place(4, "Delta", 20, 0.6m)]),
            ],
            Entry(1, "Alpha", 2m, true),
            Entry(2, "Beta", 5m, true),
            Entry(4, "Delta", 5m, true),
            Entry(5, "Epsilon", 5m, true));

        var tiles = document.QuerySelectorAll(".item-grid--games .item-graph-tile");
        Assert.Equal(["#cs2", "/osrs/", "#rust"], tiles.Select(tile => tile.GetAttribute("href")));
        Assert.Contains("Grand Exchange", tiles[1].TextContent, StringComparison.Ordinal);
        Assert.Contains("4,358 prices", tiles[1].TextContent, StringComparison.Ordinal);
        Assert.Equal(["cs2", "rust"], document.QuerySelectorAll(".item-stage[id]").Select(stage => stage.Id));
        Assert.Equal(["Beta", "Alpha", "Delta", "Beta"], document.QuerySelectorAll(".share-bars__name").Select(name => name.TextContent));

        // Delta sells only Rust items and Epsilon has no price now, so they are not in the table of the first game.
        Assert.Equal(["Alpha", "Beta"], document.QuerySelectorAll("table.data-table tbody th").Select(name => name.TextContent.Trim()).Order());
        Assert.Contains("3,000", document.QuerySelector("table.data-table")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Pairs_are_tiles_of_two_halves_with_the_share_of_each()
    {
        var document = await GetDocumentAsync("/marketplaces/", [], Entry(1, "Alpha", 2m, true), Entry(2, "Beta", 5m, true));

        var pair = Assert.Single(document.QuerySelectorAll(".marketplace-pair"));
        Assert.Equal("/marketplaces/alpha-vs-beta/", pair.GetAttribute("href"));
        Assert.Equal(["Alpha", "Beta"], pair.QuerySelectorAll(".marketplace-pair__name").Select(name => name.TextContent));
        Assert.All(pair.QuerySelectorAll(".marketplace-pair__value"), value => Assert.Equal("50.0%", value.TextContent));
    }

    private static GameMarketplaceReadModel Place(short identifier, string name, int priceCount, decimal cheapestShare) => new(
        identifier,
        name,
        name.ToLowerInvariant().Replace(' ', '-'),
        priceCount,
        (int)(cheapestShare * 100),
        cheapestShare,
        new DateTime(2026, 12, 16, 13, 55, 0, DateTimeKind.Utc));

    private static MarketplaceListEntryReadModel Entry(short identifier, string name, decimal sellerFee, bool confirmed) => new(
        identifier,
        name,
        name,
        name.ToLowerInvariant(),
        "https://example.invalid/",
        MarketplaceType.PeerToPeer,
        new MarketplaceFeeSettings(name, new MarketplaceFeeSchedule(MarketplaceFeeModel.Percentage, 0m, sellerFee, 0m, 0m), MarketplaceFeeNotes.None, null, null, confirmed),
        10,
        5,
        0.5m,
        new DateTime(2026, 12, 16, 13, 55, 0, DateTimeKind.Utc));

    private static async Task<List<(string Name, string? Path, string SellerFee)>> GetRowsAsync(string path, params MarketplaceListEntryReadModel[] entries) =>
        (await GetDocumentAsync(path, [], entries)).QuerySelectorAll("table.data-table tbody tr")
            .Select(row => (
                row.QuerySelector("th")!.TextContent.Trim(),
                row.QuerySelector("th a")?.GetAttribute("href"),
                row.QuerySelectorAll("td")[1].TextContent.Trim()))
            .ToList();

    private static async Task<IDocument> GetDocumentAsync(string path, GameMarketplacesReadModel[] games, params MarketplaceListEntryReadModel[] entries)
    {
        using var baseFactory = new HostingWebApplicationFactory();
        using var factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IMarketplaceListQuery>();
            services.AddScoped<IMarketplaceListQuery>(_ => new FakeMarketplaceListQuery(entries));
            services.AddScoped<IGameMarketplacesQuery>(_ => new FakeGameMarketplacesQuery(games));
            services.AddScoped<IGameShowpieceQuery, NoShowpieces>();
            var gameList = new FakeGameListQuery();
            gameList.Slugs.Add("cs2");
            services.AddScoped<IGameListQuery>(_ => gameList);
            services.RemoveAll<IPageIndexStateResolver>();
            services.AddScoped<IPageIndexStateResolver, BetaIsServed>();
        }));
        using var client = factory.CreateClient();
        return await new HtmlParser().ParseDocumentAsync(await client.GetStringAsync(new Uri(path, UriKind.Relative)));
    }

    private sealed class FakeMarketplaceListQuery(MarketplaceListEntryReadModel[] entries) : IMarketplaceListQuery
    {
        public Task<MarketplaceListReadModel> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new MarketplaceListReadModel(entries));
    }

    private sealed class FakeGameMarketplacesQuery(GameMarketplacesReadModel[] games) : IGameMarketplacesQuery
    {
        public Task<IReadOnlyList<GameMarketplacesReadModel>> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<GameMarketplacesReadModel>>(games);
    }

    private sealed class NoShowpieces : IGameShowpieceQuery
    {
        public Task<IReadOnlyList<GameShowpieceReadModel>> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<GameShowpieceReadModel>>([]);
    }

    private sealed class BetaIsServed : IPageIndexStateResolver
    {
        public Task<IndexState> ResolveAsync(string urlPath, CancellationToken cancellationToken) =>
            Task.FromResult(urlPath is "/marketplaces/beta/" or "/marketplaces/alpha-vs-beta/" ? IndexState.Indexable : IndexState.Hidden);
    }
}
