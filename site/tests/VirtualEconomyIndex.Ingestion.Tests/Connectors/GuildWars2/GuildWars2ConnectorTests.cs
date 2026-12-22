using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Ingestion.Connectors.GuildWars2;
using VirtualEconomyIndex.Ingestion.History.Contract;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.GuildWars2;

/// <summary>The prices, sales and days are those of the live sources on 2026-12-22, cut down to a few items and the fields that are read.</summary>
public sealed class GuildWars2ConnectorTests : IDisposable
{
    private const string PricesPath = "/v2/commerce/prices?ids=";
    private const string SalesPath = "/gw2/v1/items/json?fields=id,1d_sell_sold,7d_sell_value&filter=marketable:TRUE&beautify=min";

    private readonly RecordedResponseHandler handler = new();
    private readonly ServiceProvider provider;

    public GuildWars2ConnectorTests()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Configuration");
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(folder, "Ingestion.Shared.json"), optional: false)
            .AddJsonFile(Path.Combine(folder, "Ingestion.GuildWars2.json"), optional: false)
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Connectors:GuildWars2:RateLimit:TokenLimit"] = "1000",
                ["Connectors:DataWars2:RateLimit:TokenLimit"] = "1000",
                ["Connectors:GuildWars2:ItemsPerRequest"] = "3",
            })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(ConnectorTestHarness.StartTime));
        services.AddGuildWars2Connector(configuration);
        services.AddHttpClient("GuildWars2").ConfigurePrimaryHttpMessageHandler(() => handler);
        services.AddHttpClient("DataWars2").ConfigurePrimaryHttpMessageHandler(() => handler);
        provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    private GuildWars2Client Client => provider.GetRequiredService<GuildWars2Client>();

    public void Dispose()
    {
        provider.Dispose();
        handler.Dispose();
    }

    [Fact]
    public async Task Prices_are_in_copper_and_an_item_that_nobody_sells_has_no_price()
    {
        Map(PricesPath + "19721,30689,12452", "prices-2026-12-22.json");
        Map(SalesPath, "sales-2026-12-22.json");

        // The fourth item is unknown to the trading post, which answers 404 when no item of a request is known.
        handler.MapStatus(HttpMethod.Get, PricesPath + "99999", HttpStatusCode.NotFound);
        var observations = await PollAsync("19721", "30689", "12452", "99999");

        Assert.Equal(["19721", "30689", "12452"], observations.Select(observation => observation.ExternalItemIdentifier));
        Assert.Equal([1998m, 32009988m, null], observations.Select(observation => observation.LowestPrice));
        Assert.Equal([1833m, 26000000m, 60m], observations.Select(observation => observation.HighestBuyOrderPrice));
        Assert.Equal([436678, 1, 0], observations.Select(observation => observation.SalesCountLast24Hours));
        Assert.All(observations, observation => Assert.True(MarketplaceObservationValidator.IsValid(observation, out var reason), reason));
        Assert.All(observations, observation => Assert.Equal("GWCOPPER", observation.CurrencyCode));
    }

    [Fact]
    public async Task Prices_do_not_need_the_sales()
    {
        Map(PricesPath + "19721", "prices-2026-12-22.json");
        handler.MapStatus(HttpMethod.Get, SalesPath, HttpStatusCode.Forbidden);

        Assert.All(await PollAsync("19721"), observation => Assert.Null(observation.SalesCountLast24Hours));
    }

    [Fact]
    public async Task Too_many_requests_pauses_and_an_empty_list_asks_for_nothing()
    {
        Assert.Empty(await PollAsync());
        Assert.Empty(handler.ReceivedRequests);

        Map(SalesPath, "sales-2026-12-22.json");
        handler.MapStatus(HttpMethod.Get, PricesPath + "19721", HttpStatusCode.TooManyRequests);
        await Assert.ThrowsAsync<ConnectorPausedException>(() => PollAsync("19721"));
        Assert.Equal(2, handler.ReceivedRequests.Count);
    }

    [Fact]
    public async Task Item_facts_and_sales_are_read_and_a_row_without_a_name_is_left_out()
    {
        Map("/v2/items?ids=19721,2,30689&lang=en", "items-constructed.json");
        Map(SalesPath, "sales-2026-12-22.json");

        Assert.Equal(
            [new GuildWars2ItemFacts(19721, "Glob of Ectoplasm", "Trophy", "Exotic", 0, 256), new GuildWars2ItemFacts(30689, "Eternity", "Weapon", "Legendary", 80, 100000)],
            await Client.GetItemsAsync(["19721", "2", "30689"], CancellationToken.None));
        Assert.Equal(
            [new GuildWars2Sales("19721", 436678, 7644924384m), new GuildWars2Sales("30689", 1, 214259991m), new GuildWars2Sales("24", 0, 0m)],
            await Client.GetSalesAsync(CancellationToken.None));
    }

    [Fact]
    public async Task The_daily_series_starts_on_the_asked_day_and_leaves_out_a_day_without_an_offer()
    {
        Map("/gw2/v2/history/json?itemID=19721,30689&start=2026-12-18", "history-2026-12-22.json");

        var series = await Client.GetDailySeriesAsync(["19721", "30689"], new DateOnly(2026, 12, 19), CancellationToken.None);

        Assert.Equal(
            [
                new SourceDailyPoint(new DateOnly(2026, 12, 20), "AverageSale", 1979m, "GWCOPPER", 645902),
                new SourceDailyPoint(new DateOnly(2026, 12, 21), "AverageSale", 1982m, "GWCOPPER", 256812),
            ],
            series["19721"]);
        Assert.Equal([new SourceDailyPoint(new DateOnly(2026, 12, 20), "AverageSale", 31854652m, "GWCOPPER", 0)], series["30689"]);
    }

    private void Map(string path, string file) => handler.Map(HttpMethod.Get, path, FixturePath.For("GuildWars2", file));

    private async Task<List<MarketplaceObservation>> PollAsync(params string[] itemIdentifiers)
    {
        var context = new ConnectorFetchContext("gw2", "gw2", ConnectorTestHarness.StartTime.UtcDateTime, [], null, itemIdentifiers);
        List<MarketplaceObservation> observations = [];
        await foreach (var observation in provider.GetRequiredService<GuildWars2Connector>().FetchAsync(context, CancellationToken.None))
        {
            observations.Add(observation);
        }

        return observations;
    }
}
