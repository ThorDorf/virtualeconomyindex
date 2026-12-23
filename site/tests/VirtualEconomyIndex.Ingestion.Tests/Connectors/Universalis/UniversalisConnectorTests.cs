using System.Globalization;
using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Ingestion.Connectors.Universalis;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.Universalis;

/// <summary>Final Fantasy XIV prices, sales and item names from hand-written responses; the clock is at 2027-01-01 12:00:00.</summary>
public sealed class UniversalisConnectorTests
{
    private const string MarketablePath = "/api/v2/marketable";
    private const string PricesPath = "/api/v2/aggregated/Aether/2,5057,39727,44162";

    [Fact]
    public async Task EveryQualityForSaleGivesOneObservationInGil()
    {
        using var harness = CreateHarnessWithFixtures();

        var observations = await harness.FetchAllAsync();

        // The normal quality of 5057 was uploaded nine days ago, so its price is not current. Nobody sells the normal quality of 44162; 39727 is not known in the data centre.
        Assert.Equal(["2", "5057", "5057-hq", "44162", "44162-hq"], observations.Select(observation => observation.ExternalItemIdentifier));
        Assert.All(observations, observation => Assert.True(MarketplaceObservationValidator.IsValid(observation, out var reason), reason));
        Assert.All(observations, observation => Assert.Equal("FFXIVGIL", observation.CurrencyCode));
        Assert.Equal([55m, null, 1500m, null, 13500m], observations.Select(observation => observation.LowestPrice));
        Assert.Equal([250432, 12, 0, null, 8000], observations.Select(observation => observation.SalesCountLast24Hours));
        Assert.Equal("https://universalis.app/market/5057", observations[1].ListingUrl);
    }

    /// <summary>In the response, 2 costs 55 and is sold for 58; 5057 costs 1500 and 44162 costs 13500, both without a known sale price.</summary>
    [Theory]
    [InlineData(1000, 5, new[] { "2" })]
    [InlineData(13500, 5, new[] { "2", "5057-hq" })]
    [InlineData(13501, 5, new[] { "2", "5057-hq", "44162-hq" })]
    [InlineData(50, 1, new[] { "2" })]
    public async Task AHighOfferWithoutSalesNearItIsNoPrice(int highFrom, int maximumTimes, string[] priced)
    {
        using var harness = CreateHarness(new()
        {
            ["Universalis:HighOfferMinimumPrice"] = highFrom.ToString(CultureInfo.InvariantCulture),
            ["Universalis:HighOfferMaximumTimesSalePrice"] = maximumTimes.ToString(CultureInfo.InvariantCulture),
        });
        harness.Handler.Map(HttpMethod.Get, MarketablePath, Fixture("marketable-constructed.json"));
        harness.Handler.Map(HttpMethod.Get, PricesPath, Fixture("aggregated-constructed.json"));

        var observations = await harness.FetchAllAsync();

        Assert.Equal(5, observations.Count);
        Assert.Equal(priced, observations.Where(observation => observation.LowestPrice is not null).Select(observation => observation.ExternalItemIdentifier));
    }

    /// <summary>In the response, 2 costs 55 and is sold for 58.4, which is 94 percent.</summary>
    [Theory]
    [InlineData(94, 3)]
    [InlineData(95, 2)]
    public async Task AnOfferFarBelowTheSalesIsNoPrice(int minimumPercent, int priced)
    {
        using var harness = CreateHarness(new() { ["Universalis:LowOfferMinimumPercentOfSalePrice"] = minimumPercent.ToString(CultureInfo.InvariantCulture) });
        harness.Handler.Map(HttpMethod.Get, MarketablePath, Fixture("marketable-constructed.json"));
        harness.Handler.Map(HttpMethod.Get, PricesPath, Fixture("aggregated-constructed.json"));

        Assert.Equal(priced, (await harness.FetchAllAsync()).Count(observation => observation.LowestPrice is not null));
    }

    [Fact]
    public async Task APollThatIsCutShortGoesOnWhereItStopped()
    {
        using var harness = CreateHarness(new() { ["Universalis:ItemsPerRequest"] = "1", ["Universalis:ParallelRequests"] = "1" });
        harness.Handler.Map(HttpMethod.Get, MarketablePath, Fixture("marketable-constructed.json"));
        foreach (var item in new[] { 2, 5057, 39727, 44162 })
        {
            harness.Handler.Map(HttpMethod.Get, $"/api/v2/aggregated/Aether/{item}", Fixture("aggregated-constructed.json"));
        }

        // The cursor is the last item of the round before, because a round may be cut short; only the last round names its own.
        var whole = await harness.FetchAllAsync();
        Assert.Equal([null, "2", "5057", "44162"], whole.Select(observation => observation.NextResumeCursor).Chunk(5).Select(round => round[0]));

        // The next poll starts again at the beginning, and a cursor in the middle goes round the end of the list.
        Assert.Equal([2, 5057, 39727, 44162], await PollAfterAsync(harness, "44162"));
        Assert.Equal([39727, 44162, 2, 5057], await PollAfterAsync(harness, "5057"));
    }

    [Fact]
    public async Task APollReadsAtMostTheConfiguredNumberOfItems()
    {
        using var harness = CreateHarness(new()
        {
            ["Universalis:ItemsPerRequest"] = "1",
            ["Universalis:ParallelRequests"] = "2",
            ["Connectors:UniversalisAether:MaximumItemsPerCycle"] = "3",
        });
        harness.Handler.Map(HttpMethod.Get, MarketablePath, Fixture("marketable-constructed.json"));
        foreach (var item in new[] { 2, 5057, 39727, 44162 })
        {
            harness.Handler.Map(HttpMethod.Get, $"/api/v2/aggregated/Aether/{item}", Fixture("aggregated-constructed.json"));
        }

        var observations = await harness.FetchAllAsync();
        Assert.Equal("39727", observations[^1].NextResumeCursor);
        Assert.Equal([2, 5057, 44162], (await PollAfterAsync(harness, "39727")).Order());
    }

    [Fact]
    public async Task AGroupWithoutAnAnswerIsLeftOutAndNoAnswerAtAllFails()
    {
        using var harness = CreateHarness(new() { ["Universalis:ItemsPerRequest"] = "2" });
        harness.Handler.Map(HttpMethod.Get, MarketablePath, Fixture("marketable-constructed.json"));
        harness.Handler.Map(HttpMethod.Get, "/api/v2/aggregated/Aether/2,5057", Fixture("aggregated-constructed.json"));
        harness.Handler.MapStatus(HttpMethod.Get, "/api/v2/aggregated/Aether/39727,44162", HttpStatusCode.NotFound);

        Assert.Equal(5, (await harness.FetchAllAsync()).Count);

        harness.Handler.MapStatus(HttpMethod.Get, "/api/v2/aggregated/Aether/2,5057", HttpStatusCode.NotFound);
        await Assert.ThrowsAsync<HttpRequestException>(() => harness.FetchAllAsync());
    }

    [Fact]
    public async Task TooManyRequestsPauses()
    {
        using var harness = CreateHarnessWithFixtures();
        harness.Handler.MapStatus(HttpMethod.Get, PricesPath, HttpStatusCode.TooManyRequests);

        await Assert.ThrowsAsync<ConnectorPausedException>(() => harness.FetchAllAsync());
    }

    [Fact]
    public async Task ASwitchedOffConnectorSendsNoRequest()
    {
        using var harness = CreateHarness(new() { ["Connectors:UniversalisAether:Enabled"] = "false" });

        Assert.Empty(await harness.FetchAllAsync());
        Assert.Empty(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task TheItemListJoinsNamesToTheMarketableItems()
    {
        using var provider = CreateProvider(handler =>
        {
            handler.Map(HttpMethod.Get, MarketablePath, Fixture("marketable-with-dyes-constructed.json"));
            handler.Map(HttpMethod.Get, ItemSheetPath(0), Fixture("item-sheet-constructed.json"));
            handler.Map(HttpMethod.Get, ItemSheetPath(52254), Fixture("item-sheet-end-constructed.json"));
        });

        // Without any time only the marketable items are read; the next call goes on from there.
        var client = provider.GetRequiredService<IUniversalisItemClient>();
        Assert.Null(await client.GetItemsAsync(DateTime.MinValue, CancellationToken.None));
        var items = await client.GetItemsAsync(DateTime.MaxValue, CancellationToken.None);

        Assert.Equal(
            [new UniversalisItem(2, "Fire Shard", "Crystals", 3, false, 1), new UniversalisItem(5057, "Iron Ingot", "Metal", 3, true, 14),
             new UniversalisItem(13116, "Metallic Dye", "Dyes", 3, false, 1, "#0f1fa7", true), new UniversalisItem(52254, "Dye Of Many Colours", "Dyes", 3, false, 1)],
            items);
    }

    [Fact]
    public async Task ADayOfSalesIsItsMedianPriceAndItsUnits()
    {
        using var provider = CreateProvider(handler =>
            handler.Map(HttpMethod.Get, "/api/v2/history/Aether/5057,39727?entriesWithin=7776000&entriesToReturn=9999", Fixture("history-constructed.json")));

        var sales = await provider.GetRequiredService<IUniversalisItemClient>().GetDailySalesAsync("UniversalisAether", [5057, 39727], 90, CancellationToken.None);

        // Today is not finished, and one absurd sale does not move the median.
        Assert.Equal(2, sales.Count);
        var normal = Assert.Single(sales[new UniversalisItemKey(5057, false)]);
        Assert.Equal((new DateOnly(2026, 12, 31), 1000m, 16), (normal.Date, normal.Price, normal.Volume));
        var high = Assert.Single(sales[new UniversalisItemKey(5057, true)]);
        Assert.Equal((new DateOnly(2026, 12, 31), 1500m, 5), (high.Date, high.Price, high.Volume));
    }

    [Theory]
    [InlineData("5057", 5057, false)]
    [InlineData("5057-hq", 5057, true)]
    public void AKeyIsReadBackAsWritten(string text, int identifier, bool isHighQuality)
    {
        Assert.True(UniversalisItemKey.TryParse(text, out var key));
        Assert.Equal(new UniversalisItemKey(identifier, isHighQuality), key);
        Assert.Equal(text, key.ToString());
        Assert.False(UniversalisItemKey.TryParse("hq", out _));
    }

    private static async Task<IEnumerable<int>> PollAfterAsync(ConnectorTestHarness<UniversalisAetherConnector> harness, string cursor)
    {
        var before = harness.Handler.ReceivedRequests.Count;
        await harness.FetchAllAsync(new ConnectorFetchContext("ffxiv", "ffxiv", harness.TimeProvider.GetUtcNow().UtcDateTime, [], cursor));
        return harness.Handler.ReceivedRequests.Skip(before + 1).Select(request => int.Parse(request.RequestUri!.Segments[^1], CultureInfo.InvariantCulture)).ToList();
    }

    private static string ItemSheetPath(int after) =>
        $"/api/sheet/Item?fields=Name,CanBeHq,LevelItem@as(raw),ItemSearchCategory.Name,ItemSearchCategory.Category,AdditionalData.Color,AdditionalData.IsMetallic&limit=500&after={after}";

    private static string Fixture(string name) => FixturePath.For("Universalis", name);

    private static ConnectorTestHarness<UniversalisAetherConnector> CreateHarnessWithFixtures()
    {
        var harness = CreateHarness([]);
        harness.Handler.Map(HttpMethod.Get, MarketablePath, Fixture("marketable-constructed.json"));
        harness.Handler.Map(HttpMethod.Get, PricesPath, Fixture("aggregated-constructed.json"));
        return harness;
    }

    private static ConnectorTestHarness<UniversalisAetherConnector> CreateHarness(Dictionary<string, string?> overrides) =>
        ConnectorTestHarness.Create<UniversalisAetherConnector>(
            (services, configuration) => services.AddUniversalisConnectors(configuration),
            new Dictionary<string, string?>(ShippedConfiguration().AsEnumerable()
                .Where(entry => entry.Value is not null && !overrides.ContainsKey(entry.Key) && !entry.Key.Contains(":RateLimit:", StringComparison.Ordinal)))
                .Concat(overrides)
                .ToDictionary(entry => entry.Key, entry => entry.Value));

    private static ServiceProvider CreateProvider(Action<RecordedResponseHandler> answer)
    {
        var configuration = ShippedConfiguration();
        RecordedResponseHandler handler = new();
        answer(handler);
        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(ConnectorTestHarness.StartTime));
        services.AddUniversalisConnectors(configuration);
        foreach (var name in new[] { "UniversalisAether", "XivApi" })
        {
            services.AddHttpClient(name).ConfigurePrimaryHttpMessageHandler(() => handler);
        }

        return services.BuildServiceProvider();
    }

    private static IConfigurationRoot ShippedConfiguration()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Configuration");
        return new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(folder, "Ingestion.Shared.json"), optional: false)
            .AddJsonFile(Path.Combine(folder, "Ingestion.Universalis.json"), optional: false)
            .Build();
    }
}
