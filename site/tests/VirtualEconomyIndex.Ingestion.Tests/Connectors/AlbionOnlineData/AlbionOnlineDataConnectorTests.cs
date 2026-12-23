using System.Net;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Ingestion.Connectors.AlbionOnlineData;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.AlbionOnlineData;

/// <summary>Rows recorded from the European server on 2026-12-22 and shortened. They are answered in code, because the item list decides the addresses.</summary>
public sealed class AlbionOnlineDataConnectorTests
{
    private const string Prices = """
        [{"item_id":"T4_BAG","city":"Caerleon","quality":1,"sell_price_min":7333,"sell_price_min_date":"2026-12-22T10:25:00","buy_price_max":0,"buy_price_max_date":"0001-01-01T00:00:00"},
         {"item_id":"T4_BAG","city":"Lymhurst","quality":1,"sell_price_min":6989,"sell_price_min_date":"2026-12-22T17:55:00","buy_price_max":4299,"buy_price_max_date":"2026-12-22T17:55:00"},
         {"item_id":"T4_ORE","city":"Fort Sterling","quality":1,"sell_price_min":55,"sell_price_min_date":"2026-12-22T17:10:00","buy_price_max":56,"buy_price_max_date":"2026-12-22T15:00:00"},
         {"item_id":"T4_BAG","city":"Fort Sterling","quality":1,"sell_price_min":5196,"sell_price_min_date":"2026-12-21T17:55:00","buy_price_max":2665,"buy_price_max_date":"2026-12-21T19:00:00"},
         {"item_id":"T4_ORE","city":"Caerleon","quality":1,"sell_price_min":0,"sell_price_min_date":"0001-01-01T00:00:00","buy_price_max":0,"buy_price_max_date":"0001-01-01T00:00:00"}]
        """;

    private static readonly DateTime NowUtc = new(2026, 12, 22, 18, 0, 0, DateTimeKind.Utc);

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(NowUtc));

    [Fact]
    public async Task APriceIsTheLowestOfferOfTheCityWithTheTimeAPlayerSawIt()
    {
        await using var provider = Create(AnswerFirst);

        var observation = Assert.Single(await FetchAsync(provider, "AlbionLymhurst"));

        Assert.True(MarketplaceObservationValidator.IsValid(observation, out var reason), reason);
        Assert.Equal(("T4_BAG", 6989m, 4299m, "ALBSILVER"), (observation.ExternalItemIdentifier, observation.LowestPrice, observation.HighestBuyOrderPrice, observation.CurrencyCode));
        Assert.Equal((NowUtc, NowUtc.AddMinutes(-5)), (observation.ObservedAtUtc, observation.ReportedAtUtc));
        Assert.Equal(DateTimeKind.Utc, observation.ReportedAtUtc!.Value.Kind);
    }

    [Fact]
    public async Task AnOfferNobodySawForADayAndABuyOrderAboveTheOfferAreLeftOut()
    {
        await using var provider = Create(AnswerFirst);

        var observation = Assert.Single(await FetchAsync(provider, "AlbionFortSterling"));

        Assert.Equal(("T4_ORE", 55m, (decimal?)null), (observation.ExternalItemIdentifier, observation.LowestPrice, observation.HighestBuyOrderPrice));
    }

    [Fact]
    public async Task ACityWithoutAnyCurrentPriceFailsInsteadOfTakingItsItemsOffTheSite()
    {
        await using var provider = Create(AnswerFirst);

        await Assert.ThrowsAsync<HttpRequestException>(() => FetchAsync(provider, "AlbionThetford"));
    }

    [Fact]
    public async Task TheCitiesShareTheAnswersOfOneRoundAndACutRoundIsContinued()
    {
        var failures = 1;
        await using var provider = Create(path => path.Contains("T8_", StringComparison.Ordinal) && Interlocked.Decrement(ref failures) >= 0 ? null : AnswerFirst(path));
        var requests = provider.GetRequiredService<AnsweringHandler>().Requests;

        await Assert.ThrowsAnyAsync<Exception>(() => FetchAsync(provider, "AlbionCaerleon"));
        await FetchAsync(provider, "AlbionCaerleon");
        await FetchAsync(provider, "AlbionLymhurst");
        var oneRound = requests.Distinct().Count();
        clock.Advance(TimeSpan.FromMinutes(30));
        await FetchAsync(provider, "AlbionCaerleon");

        Assert.InRange(requests.Count, 2 * oneRound, (2 * oneRound) + 8);
        Assert.All(requests, path => Assert.InRange(path.Length, 1, 4000));
        Assert.All(requests, path => Assert.EndsWith("?locations=Brecilien,Bridgewatch,Caerleon,Fort%20Sterling,Lymhurst,Martlock,Thetford&qualities=1", path, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ADayOfHistoryIsTheMiddleOfTheCitiesAndTheUnitsOfAll()
    {
        await using var provider = Create(_ => """
            [{"location":"Caerleon","item_id":"T4_BAG","quality":1,"data":[{"item_count":10,"avg_price":7000,"timestamp":"2026-12-20T00:00:00"},{"item_count":2,"avg_price":7100,"timestamp":"2026-12-21T00:00:00"}]},
             {"location":"Lymhurst","item_id":"T4_BAG","quality":1,"data":[{"item_count":500,"avg_price":6000,"timestamp":"2026-12-20T00:00:00"}]},
             {"location":"Thetford","item_id":"T4_BAG","quality":1,"data":[{"item_count":1,"avg_price":900000,"timestamp":"2026-12-20T00:00:00"},{"item_count":4,"avg_price":6100,"timestamp":"2026-12-21T00:00:00"}]}]
            """);

        var series = await provider.GetRequiredService<IAlbionOnlineTradeClient>().GetDailySeriesAsync(["T4_BAG", "T4_BAG@1"], new DateOnly(2026, 6, 25), CancellationToken.None);

        var days = Assert.Single(series).Value;
        Assert.Equal(
            [(new DateOnly(2026, 12, 20), 7000m, 511, "AverageSale"), (new DateOnly(2026, 12, 21), 6600m, 6, "AverageSale")],
            days.Select(day => (day.Date, day.Price, day.Volume!.Value, day.PriceKind)));
        Assert.Contains("/history/T4_BAG,T4_BAG%401.json", Assert.Single(provider.GetRequiredService<AnsweringHandler>().Requests), StringComparison.Ordinal);
    }

    [Fact]
    public void TheItemListHasOneNameAndOneIdentifierPerItem()
    {
        var items = new AlbionOnlineItemList().Items;

        Assert.InRange(items.Count, 3000, 6000);
        Assert.Equal(items.Count, items.Select(item => item.Identifier).Distinct(StringComparer.Ordinal).Count());
        Assert.All(items, item => Assert.False(string.IsNullOrWhiteSpace(item.Name)));
        Assert.All(items, item => Assert.False(string.IsNullOrWhiteSpace(item.Category)));
        Assert.All(items, item => Assert.NotEmpty(item.Enchantments));
        Assert.Equal(("Adept's Bag", 4, "T4_BAG@2"), Describe(items.Single(item => item.Identifier == "T4_BAG")));

        static (string Name, int? Tier, string External) Describe(AlbionOnlineItem item) => (item.Name, item.Tier, item.GetExternalIdentifier(2));
    }

    /// <summary>The prices for the request with the first item of the list, nothing for the others.</summary>
    private static string AnswerFirst(string path) => path.Contains($"/{new AlbionOnlineItemList().Items[0].Identifier},", StringComparison.Ordinal) ? Prices : "[]";

    private static async Task<List<MarketplaceObservation>> FetchAsync(ServiceProvider provider, string connectorName)
    {
        List<MarketplaceObservation> observations = [];
        var context = new ConnectorFetchContext("albion", "albion", NowUtc, [], null);
        await foreach (var observation in provider.GetServices<IMarketplaceConnector>().Single(candidate => candidate.ConnectorName == connectorName).FetchAsync(context, CancellationToken.None))
        {
            observations.Add(observation);
        }

        return observations;
    }

    private ServiceProvider Create(Func<string, string?> answer)
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Configuration");
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(folder, "Ingestion.Shared.json"), optional: false)
            .AddJsonFile(Path.Combine(folder, "Ingestion.AlbionOnlineData.json"), optional: false)
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Connectors:AlbionCaerleon:RateLimit:TokenLimit"] = "1000",
                ["Connectors:AlbionCaerleon:RateLimit:TokensPerPeriod"] = "1000",
            })
            .Build();
        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(clock);
        services.AddSingleton(new AnsweringHandler(answer));
        services.AddAlbionOnlineDataConnectors(configuration);
        services.AddHttpClient("AlbionCaerleon").ConfigurePrimaryHttpMessageHandler(provider => provider.GetRequiredService<AnsweringHandler>());
        return services.BuildServiceProvider();
    }

    private sealed class AnsweringHandler(Func<string, string?> answer) : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.PathAndQuery;
            lock (Requests)
            {
                Requests.Add(path);
            }

            return Task.FromResult(answer(path) is { } body
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") }
                : new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }
}
