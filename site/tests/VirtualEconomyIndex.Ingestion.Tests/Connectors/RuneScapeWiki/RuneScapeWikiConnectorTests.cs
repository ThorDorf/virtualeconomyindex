using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Ingestion.Connectors.RuneScapeWiki;
using VirtualEconomyIndex.Ingestion.History.Contract;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.RuneScapeWiki;

/// <summary>The fixtures named constructed are written from the documentation; the recorded ones are parts of real responses, without the wiki's texts and icon names.</summary>
public sealed class RuneScapeWikiConnectorTests
{
    private const string LatestPath = "/api/v1/osrs/latest";
    private const string DailyVolumePath = "/api/v1/osrs/24h";
    private const string MappingPath = "/api/v1/osrs/mapping";

    [Fact]
    public async Task EveryItemGivesOneObservationWithBothPricesInTheGameCurrency()
    {
        using var harness = CreateHarnessWithFixtures();

        var observations = await harness.FetchAllAsync();

        Assert.Equal(["554", "4151", "20011", "11920", "2585"], observations.Select(observation => observation.ExternalItemIdentifier));
        Assert.All(observations, observation => Assert.Equal("OSRSCOINS", observation.CurrencyCode));
        Assert.All(observations, observation => Assert.True(MarketplaceObservationValidator.IsValid(observation, out var reason), reason));
        var whip = observations[1];
        Assert.Equal(1500000m, whip.LowestPrice);
        Assert.Equal(1480000m, whip.HighestBuyOrderPrice);
        Assert.Equal(750, whip.SalesCountLast24Hours);
        Assert.Null(whip.Quantity);
        Assert.Equal("https://oldschool.runescape.wiki/w/Special:Lookup?type=item&id=4151", whip.ListingUrl);
    }

    [Fact]
    public async Task APricePastTheRangeOfA32BitIntegerIsKept()
    {
        using var harness = CreateHarnessWithFixtures();

        var axe = (await harness.FetchAllAsync()).Single(observation => observation.ExternalItemIdentifier == "20011");

        Assert.Equal(8194000000m, axe.LowestPrice);
    }

    [Fact]
    public async Task AnItemWithoutATradeOrWithOnlyAnOldOneHasNoPrice()
    {
        using var harness = CreateHarnessWithFixtures();

        var observations = await harness.FetchAllAsync();

        var neverTraded = observations.Single(observation => observation.ExternalItemIdentifier == "11920");
        Assert.Null(neverTraded.LowestPrice);
        Assert.Null(neverTraded.HighestBuyOrderPrice);
        Assert.Equal(0, neverTraded.SalesCountLast24Hours);

        // The last instant buy is ten days old, the last instant sell one hour.
        var staleBuy = observations.Single(observation => observation.ExternalItemIdentifier == "2585");
        Assert.Null(staleBuy.LowestPrice);
        Assert.Equal(85000m, staleBuy.HighestBuyOrderPrice);
    }

    [Fact]
    public async Task PricesAreKeptWhenTheVolumesAreMissing()
    {
        using var harness = CreateHarnessWithFixtures();
        harness.Handler.MapStatus(HttpMethod.Get, DailyVolumePath, HttpStatusCode.NotFound);

        var observations = await harness.FetchAllAsync();

        Assert.Equal(5, observations.Count);
        Assert.All(observations, observation => Assert.Null(observation.SalesCountLast24Hours));
    }

    [Fact]
    public async Task TooManyRequestsIsNotRetriedAndPauses()
    {
        using var harness = CreateHarness();
        harness.Handler.MapStatus(HttpMethod.Get, LatestPath, HttpStatusCode.TooManyRequests);

        await Assert.ThrowsAsync<ConnectorPausedException>(() => harness.FetchAllAsync());

        Assert.Single(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task AResponseWithoutDataIsAFailedPoll()
    {
        using var harness = CreateHarnessWithFixtures();
        harness.Handler.Map(HttpMethod.Get, LatestPath, FixturePath.For("RuneScapeWiki", "mapping-constructed.json"));

        await Assert.ThrowsAsync<HttpRequestException>(() => harness.FetchAllAsync());
    }

    [Fact]
    public async Task SwitchedOffConnectorSendsNoRequest()
    {
        using var harness = CreateHarness(enabled: false);

        Assert.Empty(await harness.FetchAllAsync());
        Assert.Empty(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task EveryRequestNamesTheSiteAndAContactAddress()
    {
        using var harness = CreateHarnessWithFixtures();

        await harness.FetchAllAsync();

        Assert.Equal(2, harness.Handler.ReceivedRequests.Count);
        Assert.All(harness.Handler.ReceivedRequests, request =>
        {
            var userAgent = string.Join(' ', request.Headers.GetValues("User-Agent"));
            Assert.Contains("virtualeconomyindex.com", userAgent, StringComparison.Ordinal);
            Assert.Contains("contact@virtualeconomyindex.com", userAgent, StringComparison.Ordinal);
        });
    }

    [Fact]
    public async Task TheItemListKeepsTheFactsOfTheGameAndLeavesOutRowsWithoutAName()
    {
        await using var provider = CreateItemClientProvider(out var handler);
        handler.Map(HttpMethod.Get, MappingPath, FixturePath.For("RuneScapeWiki", "mapping-constructed.json"));

        var items = await provider.GetRequiredService<IRuneScapeWikiItemClient>().GetItemsAsync("RuneScapeWiki", CancellationToken.None);

        Assert.Equal(5, items.Count);
        Assert.Equal(new RuneScapeWikiItem(4151, "Abyssal whip", true, 70, 48000, 72000, 120001), items[1]);
        Assert.Null(items[2].BuyLimit);
        Assert.False(items[0].IsMembersOnly);
    }

    [Fact]
    public async Task TheDailySeriesHasOnePointPerFinishedDayWithATrade()
    {
        await using var provider = CreateItemClientProvider(out var handler);
        handler.Map(HttpMethod.Get, "/api/v1/osrs/timeseries?timestep=24h&id=4151", FixturePath.For("RuneScapeWiki", "daily-series-constructed.json"));

        var points = await provider.GetRequiredService<IRuneScapeWikiItemClient>().GetDailySeriesAsync("RuneScapeWiki", 4151, CancellationToken.None);

        // 30 December has no trade; 1 January is today.
        Assert.Equal(
            [
                new SourceDailyPoint(new DateOnly(2026, 12, 28), "AverageSale", 1400000m, "OSRSCOINS", 500),
                new SourceDailyPoint(new DateOnly(2026, 12, 29), "AverageSale", 1410000m, "OSRSCOINS", 150),
                new SourceDailyPoint(new DateOnly(2026, 12, 31), "AverageSale", 1450000.5m, "OSRSCOINS", 500),
            ],
            points);
    }

    [Fact]
    public async Task TheRecordedResponsesOfRuneScape3AreRead()
    {
        await using var provider = CreateItemClientProvider(out var handler);
        handler.Map(HttpMethod.Get, "/api/v2/rs/mapping", FixturePath.For("RuneScapeWiki", "rs3-mapping-recorded-2026-12-22.json"));
        handler.Map(HttpMethod.Get, "/api/v2/rs/timeseries?lookback=1y&id=561", FixturePath.For("RuneScapeWiki", "rs3-daily-series-recorded-2026-12-22.json"));
        var client = provider.GetRequiredService<IRuneScapeWikiItemClient>();

        var items = await client.GetItemsAsync("RuneScape3Wiki", CancellationToken.None);
        var points = await client.GetDailySeriesAsync("RuneScape3Wiki", 561, CancellationToken.None);

        Assert.Contains(items, item => item is { Identifier: 561, Name: "Nature rune" });
        Assert.Equal(3, points.Count);
        Assert.Equal(new DateOnly(2026, 7, 23), points[0].Date);
        Assert.All(points, point => Assert.Equal("RSCOINS", point.CurrencyCode));
    }

    [Fact]
    public async Task TheGuidePriceIsReadForRuneScape3Only()
    {
        await using var provider = CreateItemClientProvider(out var handler);
        handler.Map(HttpMethod.Get, "/exchange/history/rs/all?id=561", FixturePath.For("RuneScapeWiki", "rs3-guide-series-recorded-2026-12-23.json"));
        var client = provider.GetRequiredService<IRuneScapeWikiItemClient>();

        var points = await client.GetGuideSeriesAsync("RuneScape3Wiki", 561, CancellationToken.None);

        Assert.Equal(4, points.Count);
        Assert.Equal(new DateOnly(2008, 5, 21), points[0].Date);
        Assert.Equal(new SourceDailyPoint(new DateOnly(2026, 12, 22), "GuidePrice", 345m, "RSCOINS", 7821891), points[^1]);
        Assert.Empty(await client.GetGuideSeriesAsync("RuneScapeWiki", 561, CancellationToken.None));
    }

    [Fact]
    public async Task ASeriesThatIsNotDailyIsRefused()
    {
        await using var provider = CreateItemClientProvider(out var handler);
        handler.Map(HttpMethod.Get, "/api/v2/rs/timeseries?lookback=1y&id=561", FixturePath.For("RuneScapeWiki", "rs3-six-hour-series-constructed.json"));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            provider.GetRequiredService<IRuneScapeWikiItemClient>().GetDailySeriesAsync("RuneScape3Wiki", 561, CancellationToken.None));
    }

    private static ConnectorTestHarness<RuneScapeWikiConnector> CreateHarness(bool enabled = true) =>
        ConnectorTestHarness.Create<RuneScapeWikiConnector>(
            (services, configuration) => services.AddRuneScapeWikiConnector(configuration),
            new Dictionary<string, string?> { ["Connectors:RuneScapeWiki:Enabled"] = enabled ? "true" : "false" });

    private static ConnectorTestHarness<RuneScapeWikiConnector> CreateHarnessWithFixtures()
    {
        var harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, LatestPath, FixturePath.For("RuneScapeWiki", "latest-constructed.json"));
        harness.Handler.Map(HttpMethod.Get, DailyVolumePath, FixturePath.For("RuneScapeWiki", "daily-volume-constructed.json"));
        return harness;
    }

    private static ServiceProvider CreateItemClientProvider(out RecordedResponseHandler handler)
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Configuration");
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(folder, "Ingestion.Shared.json"), optional: false)
            .AddJsonFile(Path.Combine(folder, "Ingestion.RuneScapeWiki.json"), optional: false)
            .AddJsonFile(Path.Combine(folder, "Ingestion.RuneScape3Wiki.json"), optional: false)
            .Build();
        var recorded = new RecordedResponseHandler();
        handler = recorded;
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(ConnectorTestHarness.StartTime));
        services.AddRuneScapeWikiConnector(configuration);
        foreach (var connectorName in new[] { "RuneScapeWiki", "RuneScape3Wiki" })
        {
            services.AddHttpClient(connectorName).ConfigurePrimaryHttpMessageHandler(() => recorded);
        }

        return services.BuildServiceProvider();
    }
}
