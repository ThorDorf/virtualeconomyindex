using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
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

    private RouteMapBuilder Builder() => new(
        new NoRoutes(),
        new NoComparison(),
        DisplayFormatterFactory.Create(pageCurrency: new EveCurrency()),
        factory.Services.GetRequiredService<IStringLocalizer<RouteMapBuilder>>(),
        factory.Services.GetRequiredService<IOptions<RouteMapOptions>>());

    private static MarketplaceComparisonRowReadModel Row(string connector, string name, decimal ask, decimal? bid)
    {
        PriceReadModel Price(decimal amount) => new(amount, "EVEISK", name, connector, new DateTime(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc));
        return new(1, connector, name, connector, default, Price(ask), null, null, 10, bid is { } amount ? Price(amount) : null, null, false, null, PriceFreshness.Current);
    }

    private sealed class EveCurrency : IPageCurrency
    {
        public string? GameCurrencyCode => "EVEISK";
    }

    private sealed class NoRoutes : ITradeRouteQuery
    {
        public Task<IReadOnlyList<TradeRouteReadModel>> GetBestAsync(string gameSlug, decimal saleTaxPercent, int minimumQuantity, int count, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TradeRouteReadModel>>([]);
    }

    private sealed class NoComparison : IMarketplaceComparisonQuery
    {
        public Task<MarketplaceComparisonReadModel?> GetAsync(int variantIdentifier, CancellationToken cancellationToken) => Task.FromResult<MarketplaceComparisonReadModel?>(null);
    }
}
