using System.Net;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Ingestion.Connectors.EveSwaggerInterface;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.EveSwaggerInterface;

/// <summary>Hand-written responses in the published format. They are answered in code because the paging needs response headers.</summary>
public sealed class EveSwaggerInterfaceConnectorTests
{
    private const string Orders = "/latest/markets/10000002/orders/?order_type=all&page=";

    private static readonly Dictionary<string, string> TwoPages = new()
    {
        [Orders + "1"] = """
            [{"type_id":34,"location_id":60003760,"is_buy_order":false,"price":4.25,"volume_remain":1000,"system_id":30000142},
             {"type_id":34,"location_id":60003760,"is_buy_order":true,"price":3.9,"volume_remain":500},
             {"type_id":34,"location_id":60003761,"is_buy_order":false,"price":1.0,"volume_remain":9}]
            """,
        [Orders + "2"] = """
            [{"type_id":34,"location_id":60003760,"is_buy_order":false,"price":4.11,"volume_remain":50},
             {"type_id":34,"location_id":60003760,"is_buy_order":true,"price":4.02,"volume_remain":7},
             {"type_id":44992,"location_id":60003760,"is_buy_order":true,"price":5100000,"volume_remain":7}]
            """,
    };

    [Fact]
    public async Task TwoPagesGiveOneObservationPerItemWithTheBestPricesOfTheStation()
    {
        await using var provider = Create(TwoPages, pageCount: 2, errorsLeft: 100);

        var observations = await FetchAsync(provider);

        Assert.Equal(["34", "44992"], observations.Select(observation => observation.ExternalItemIdentifier));
        Assert.All(observations, observation => Assert.True(MarketplaceObservationValidator.IsValid(observation, out var reason), reason));
        Assert.Equal((4.11m, 4.02m, 1050, "EVEISK"), (observations[0].LowestPrice, observations[0].HighestBuyOrderPrice, observations[0].Quantity, observations[0].CurrencyCode));
        Assert.Equal(((decimal?)null, 5100000m), (observations[1].LowestPrice, observations[1].HighestBuyOrderPrice));
    }

    [Fact]
    public async Task PlexComesFromTheMarketThatIsOpenEverywhere()
    {
        Dictionary<string, string> answers = new(TwoPages)
        {
            ["/latest/markets/19000001/orders/?order_type=all&page=1"] = """[{"type_id":44992,"location_id":60005686,"is_buy_order":false,"price":5200000,"volume_remain":30}]""",
            ["/latest/markets/19000001/history/?type_id=44992"] = """[{"average":5130000,"date":"2026-12-20","volume":1000000}]""",
        };
        await using var provider = Create(answers, pageCount: 1, errorsLeft: 100);

        Assert.Equal(5200000m, (await FetchAsync(provider)).Single(observation => observation.ExternalItemIdentifier == "44992").LowestPrice);
        Assert.Single(await provider.GetRequiredService<IEveItemClient>().GetDailySeriesAsync("EveJita", 44992, CancellationToken.None));
    }

    [Fact]
    public async Task ALastPageThatDisappearedIsTheEnd()
    {
        await using var provider = Create(TwoPages, pageCount: 3, errorsLeft: 100);

        Assert.Equal(2, (await FetchAsync(provider)).Count);
    }

    [Fact]
    public async Task ThePollStopsBeforeTheSourceShutsUsOut()
    {
        await using var provider = Create(TwoPages, pageCount: 2, errorsLeft: 20);

        await Assert.ThrowsAsync<HttpRequestException>(() => FetchAsync(provider));
        Assert.Single(provider.GetRequiredService<PagedHandler>().Requests);
    }

    [Fact]
    public async Task ItemsGetTheirNameAndTheirTopMarketGroup()
    {
        await using var provider = Create(
            new()
            {
                ["/latest/markets/groups/"] = "[4,5,9,1857]",
                ["/latest/markets/groups/4/"] = """{"market_group_id":4,"name":"Ships","description":"","types":[]}""",
                ["/latest/markets/groups/5/"] = """{"market_group_id":5,"name":"Standard Frigates","parent_group_id":4,"description":"","types":[587]}""",
                ["/latest/markets/groups/9/"] = """{"market_group_id":9,"name":"","description":"","types":[]}""",
                ["/latest/markets/groups/1857/"] = """{"market_group_id":1857,"name":"Minerals","parent_group_id":9,"description":"","types":[34,35]}""",
                ["/latest/universe/names/"] = """[{"category":"inventory_type","id":34,"name":"Tritanium"},{"category":"inventory_type","id":587,"name":"Rifter"}]""",
            },
            pageCount: 1,
            errorsLeft: 100);

        var items = await provider.GetRequiredService<IEveItemClient>().GetItemsAsync(DateTime.MaxValue, CancellationToken.None);

        Assert.Equal([new EveItem(34, "Tritanium", "Ship Equipment", "Minerals"), new EveItem(587, "Rifter", "Ships", "Standard Frigates")], items);
    }

    [Fact]
    public async Task HistoryIsTheAveragePriceAndTheUnitsOfEachDay()
    {
        await using var provider = Create(
            new() { ["/latest/markets/10000002/history/?type_id=34"] = """[{"average":4.05,"date":"2026-12-20","highest":4.2,"lowest":3.9,"order_count":2100,"volume":7500000000}]""" },
            pageCount: 1,
            errorsLeft: 100);
        var client = provider.GetRequiredService<IEveItemClient>();

        var day = Assert.Single(await client.GetDailySeriesAsync("EveJita", 34, CancellationToken.None));

        Assert.Equal((new DateOnly(2026, 12, 20), 4.05m, int.MaxValue, "AverageSale"), (day.Date, day.Price, day.Volume, day.PriceKind));
        Assert.Empty(await client.GetDailySeriesAsync("EveJita", 1, CancellationToken.None));
    }

    private static async Task<List<MarketplaceObservation>> FetchAsync(ServiceProvider provider)
    {
        List<MarketplaceObservation> observations = [];
        var context = new ConnectorFetchContext("eve", "eve", DateTime.UtcNow, [], null);
        await foreach (var observation in provider.GetRequiredService<EveJitaConnector>().FetchAsync(context, CancellationToken.None))
        {
            observations.Add(observation);
        }

        return observations;
    }

    private static ServiceProvider Create(Dictionary<string, string> answers, int pageCount, int errorsLeft)
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Configuration");
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(folder, "Ingestion.Shared.json"), optional: false)
            .AddJsonFile(Path.Combine(folder, "Ingestion.EveSwaggerInterface.json"), optional: false)
            .Build();
        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton(new PagedHandler(answers, pageCount, errorsLeft));
        services.AddEveSwaggerInterfaceConnectors(configuration);
        foreach (var name in new[] { "EveJita", "EveAmarr" })
        {
            services.AddHttpClient(name).ConfigurePrimaryHttpMessageHandler(provider => provider.GetRequiredService<PagedHandler>());
        }

        return services.BuildServiceProvider();
    }

    private sealed class PagedHandler(Dictionary<string, string> answers, int pageCount, int errorsLeft) : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.PathAndQuery;
            lock (Requests)
            {
                Requests.Add(path);
            }

            var response = answers.TryGetValue(path, out var body)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") }
                : new HttpResponseMessage(HttpStatusCode.NotFound);
            response.Headers.Add("X-Pages", pageCount.ToString(System.Globalization.CultureInfo.InvariantCulture));
            response.Headers.Add("X-ESI-Error-Limit-Remain", errorsLeft.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return Task.FromResult(response);
        }
    }
}
