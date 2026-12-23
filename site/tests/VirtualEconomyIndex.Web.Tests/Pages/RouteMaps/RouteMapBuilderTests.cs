using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.RouteMaps;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.RouteMaps;

public sealed class RouteMapBuilderTests : IDisposable
{
    private readonly HostingWebApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Fact]
    public void The_best_trip_buys_an_offer_and_sells_to_an_order_less_the_tax()
    {
        // Dodixie to Jita: 3.66 x 0.925 - 3.17 = 0.2155. Amarr to Jita: 3.66 x 0.925 - 3.25 = 0.1355.
        var map = Builder().Build("eve", [Row("EveDodixie", "Dodixie", 3.17m, 2.84m), Row("EveAmarr", "Amarr", 3.25m, 3.03m), Row("EveJita", "Jita", 3.92m, 3.66m)])!;

        Assert.Equal(("Dodixie", "Jita"), (map.From!.Name, map.To!.Name));
        Assert.Equal("0.22 ISK", map.ProfitText);
        Assert.Contains("15 safe jumps", map.Lead, StringComparison.Ordinal);
        Assert.Equal(3, map.Jumps.Count);
        Assert.Equal(34, map.Jumps["Amarr|Dodixie"]);
    }

    [Fact]
    public void A_trip_that_the_tax_eats_is_not_a_trip()
    {
        // 107 x 0.925 = 98.98, less than the 100 paid.
        var map = Builder().Build("eve", [Row("EveHek", "Hek", 100m, 90m), Row("EveJita", "Jita", 110m, 107m)])!;

        Assert.Null(map.From);
        Assert.Null(map.ProfitText);
        Assert.StartsWith("Hek is cheapest, at 100.00 ISK. The best order elsewhere is in Jita", map.Lead, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_a_second_market_or_a_map_there_is_none()
    {
        Assert.Null(Builder().Build("eve", [Row("EveHek", "Hek", 100m, 90m)]));
        Assert.Null(Builder().Build("ffxiv", [Row("UniversalisAether", "Aether", 1m, null), Row("UniversalisLight", "Light", 2m, null)]));
    }

    [Fact]
    public void Every_pair_of_hubs_has_its_jumps_and_a_place_inside_the_drawing()
    {
        var game = factory.Services.GetRequiredService<IOptions<RouteMapOptions>>().Value.Games["eve"];

        Assert.Equal(game.Hubs.Count * (game.Hubs.Count - 1) / 2, game.Hubs.Sum(hub => hub.Value.Jumps.Count));
        Assert.All(game.Hubs.Values, hub => Assert.True(hub.X > 0 && hub.X < game.Width && hub.Y > 0 && hub.Y < game.Height));
        Assert.All(game.Hubs.Values.SelectMany(hub => hub.Jumps.Keys), name => Assert.Contains(name, game.Hubs.Keys));
    }

    [Fact]
    public void Where_trips_sell_by_offer_the_dearest_city_counts_and_an_odd_offer_does_not()
    {
        // 1,300 x 0.895 - 1,000 = 163.5. The 9,000 in Lymhurst and the 100 in Martlock are more than 1.5 times off the usual 1,100.
        var map = Builder("ALBSILVER").Build(
            "albion",
            [Row("AlbionThetford", "Thetford", 1000m, null), Row("AlbionCaerleon", "Caerleon", 1300m, 5m), Row("AlbionLymhurst", "Lymhurst", 9000m, null), Row("AlbionMartlock", "Martlock", 100m, null)],
            1100m)!;

        Assert.Equal(("Thetford", "Caerleon"), (map.From!.Name, map.To!.Name));
        Assert.StartsWith("Buy in Thetford for 1,000 silver and offer it in Caerleon for 1,300 silver", map.Lead, StringComparison.Ordinal);
        Assert.Equal(4, map.Hubs.Count);
        Assert.Equal(["Brecilien", "Bridgewatch", "Fort Sterling"], map.EmptyPlaces!.Select(place => place.Name).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData(20, "seen this hour", false)]
    [InlineData(200, "seen 3 h ago", false)]
    [InlineData(900, "seen 15 h ago", true)]
    public void A_reported_price_says_how_old_it_is(int minutes, string expected, bool isFaint)
    {
        var map = Builder().Build("albion", [Row("AlbionThetford", "Thetford", 1000m, null, Now.AddMinutes(-minutes)), Row("AlbionCaerleon", "Caerleon", 1300m, null)])!;

        Assert.Equal((expected, isFaint), (map.Hubs[0].AgeText, map.Hubs[0].IsFaint));
        Assert.Equal((null, false), (map.Hubs[1].AgeText, map.Hubs[1].IsFaint));
    }

    [Fact]
    public void The_page_of_the_game_makes_no_trip_with_an_old_price()
    {
        MarketplaceComparisonRowReadModel[] rows = [Row("AlbionThetford", "Thetford", 1000m, null, Now.AddHours(-20)), Row("AlbionCaerleon", "Caerleon", 1300m, null, Now)];

        Assert.NotNull(Builder().Build("albion", rows)!.From);
        Assert.Null(Builder().Build("albion", rows, onlyRecent: true)!.From);
    }

    [Fact]
    public void Every_place_of_every_map_is_inside_the_drawing()
    {
        Assert.All(
            factory.Services.GetRequiredService<IOptions<RouteMapOptions>>().Value.Games.Values,
            game => Assert.All(game.Hubs.Values, hub => Assert.True(hub.X > 0 && hub.X < game.Width && hub.Y > 0 && hub.Y < game.Height)));
        Assert.Equal(7, factory.Services.GetRequiredService<IOptions<RouteMapOptions>>().Value.Games["albion"].Hubs.Count);
    }

    private static readonly DateTime Now = new(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);

    private RouteMapBuilder Builder(string currency = "EVEISK") => new(
        new NoRoutes(),
        new NoComparison(),
        DisplayFormatterFactory.Create(pageCurrency: new GameCurrency(currency)),
        factory.Services.GetRequiredService<IStringLocalizer<RouteMapBuilder>>(),
        factory.Services.GetRequiredService<IOptions<RouteMapOptions>>(),
        new FakeTimeProvider(new DateTimeOffset(Now)));

    private static MarketplaceComparisonRowReadModel Row(string connector, string name, decimal ask, decimal? bid, DateTime? reportedAtUtc = null)
    {
        PriceReadModel Price(decimal amount) => new(amount, "EVEISK", name, connector, new DateTime(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc));
        return new(1, connector, name, connector, default, Price(ask), null, null, 10, bid is { } amount ? Price(amount) : null, null, false, null, PriceFreshness.Current, reportedAtUtc);
    }

    private sealed class GameCurrency(string code) : IPageCurrency
    {
        public string? GameCurrencyCode => code;
    }

    private sealed class NoRoutes : ITradeRouteQuery
    {
        public Task<IReadOnlyList<TradeRouteReadModel>> GetBestAsync(string gameSlug, decimal saleTaxPercent, int minimumQuantity, TradeRouteRules rules, int count, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TradeRouteReadModel>>([]);
    }

    private sealed class NoComparison : IMarketplaceComparisonQuery
    {
        public Task<MarketplaceComparisonReadModel?> GetAsync(int variantIdentifier, CancellationToken cancellationToken) => Task.FromResult<MarketplaceComparisonReadModel?>(null);
    }
}
