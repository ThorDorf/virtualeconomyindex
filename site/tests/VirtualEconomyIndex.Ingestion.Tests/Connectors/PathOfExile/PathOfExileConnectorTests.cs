using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.PathOfExile;

public sealed class PathOfExileConnectorTests
{
    /// <summary>The test clock stands at 1 January 2027, 12:00, so the newest full hour is 11:00.</summary>
    private const long NewestHour = 1798801200;

    [Fact]
    public async Task PricesOfTheLeagueAreInTheReferenceCurrency()
    {
        using var harness = CreateHarness(windowHours: 1);
        harness.Handler.Map(HttpMethod.Get, PathOf(NewestHour), Fixture("hour-constructed.json"));

        var observations = await harness.FetchAllAsync();

        Assert.All(observations, observation => Assert.True(MarketplaceObservationValidator.IsValid(observation, out var reason), reason));
        Assert.All(observations, observation => Assert.Equal("POECHAOS", observation.CurrencyCode));

        // Divine Orb: 20,000 for 100 in this league, not the ratio of Standard.
        Assert.Equal(200m, PriceOf("Currency/CurrencyModValues"));

        // Only traded for Divine Orbs: 600 of them for 2, at 200 each.
        Assert.Equal(60000m, PriceOf("Currency/CurrencyDuplicate"));

        // Traded for both: (20 + 1 × 200) for 100 essences.
        Assert.Equal(2.2m, PriceOf("Currency/CurrencyEssenceHorror1"));

        // A trade for another item adds to the volume and not to the price.
        Assert.Equal(2.5m, PriceOf("Currency/CurrencyGemQuality"));
        Assert.Equal(29, observations.Single(observation => observation.ExternalItemIdentifier == "Currency/CurrencyGemQuality").SalesCountLast24Hours);

        // No price: never traded for a reference currency, no trade at all, and the reference currency itself.
        Assert.Equal(4, observations.Count);

        decimal? PriceOf(string identifier) => observations.Single(observation => observation.ExternalItemIdentifier == identifier).LowestPrice;
    }

    /// <summary>
    /// Recorded on 22 December 2026, cut to five items and three leagues. poe.ninja showed 230.7 for a Divine Orb and 301,349 for a
    /// Mirror of Kalandra in the same hour.
    /// </summary>
    [Fact]
    public async Task ARecordedHourGivesThePricesPlayersSaw()
    {
        using var handler = new RecordedResponseHandler();
        handler.Map(HttpMethod.Get, PathOf(1797951600), Fixture("hour-2026-12-22-15.json"));
        await using var provider = CreateShippedProvider("PathOfExile", handler);

        var hour = await provider.GetRequiredService<IPathOfExileExchangeClient>().GetHourAsync("PathOfExile", new DateTime(2026, 12, 22, 15, 0, 0, DateTimeKind.Utc), CancellationToken.None);

        Assert.Equal(4, hour!.Items.Count);
        Assert.Equal(230.32m, Math.Round(hour.Items["Currency/CurrencyModValues"].Price, 2));
        Assert.Equal(299905m, Math.Round(hour.Items["Currency/CurrencyDuplicate"].Price, 0));
        Assert.Equal(0.56m, Math.Round(hour.Items["Currency/CurrencyCorrupt"].Price, 2));
    }

    /// <summary>Recorded in the same hour, cut to four orbs: the second game has its own address, league and reference currency, the Exalted Orb.</summary>
    [Fact]
    public async Task ARecordedHourOfPathOfExile2IsPricedInExaltedOrbs()
    {
        using var handler = new RecordedResponseHandler();
        handler.Map(HttpMethod.Get, "/api/currency-exchange/poe2/1797951600", Fixture("hour-poe2-2026-12-22-15.json"));
        await using var provider = CreateShippedProvider("PathOfExile2", handler);

        var hour = await provider.GetRequiredService<IPathOfExileExchangeClient>().GetHourAsync("PathOfExile2", new DateTime(2026, 12, 22, 15, 0, 0, DateTimeKind.Utc), CancellationToken.None);

        Assert.Equal(3, hour!.Items.Count);
        Assert.Equal(307.16m, Math.Round(hour.Items["Currency/CurrencyModValues"].Price, 2));
        Assert.Equal(10.70m, Math.Round(hour.Items["Currency/CurrencyRerollRare"].Price, 2));
        Assert.Equal(598216m, Math.Round(hour.Items["Currency/CurrencyDuplicate"].Price, 0));
    }

    [Fact]
    public async Task AnHourIsRequestedOnceAndTheNewestAgainUntilItIsPublished()
    {
        using var harness = CreateHarness(windowHours: 3);
        harness.Handler.Map(HttpMethod.Get, PathOf(NewestHour), Fixture("hour-not-published-constructed.json"));
        harness.Handler.Map(HttpMethod.Get, PathOf(NewestHour - 3600), Fixture("hour-constructed.json"));
        harness.Handler.Map(HttpMethod.Get, PathOf(NewestHour - 7200), Fixture("hour-constructed.json"));

        Assert.All(await harness.FetchAllAsync(), observation => Assert.Null(observation.SalesCountLast24Hours));
        Assert.Equal(2, harness.Handler.ReceivedRequests.Count);
        var second = await harness.FetchAllAsync();
        Assert.Equal(4, harness.Handler.ReceivedRequests.Count);

        // The volume is there once only the newest hour is missing: 101 in each of the two hours.
        Assert.Equal(202, second.Single(observation => observation.ExternalItemIdentifier == "Currency/CurrencyModValues").SalesCountLast24Hours - (2 * 600));

        harness.Handler.Map(HttpMethod.Get, PathOf(NewestHour), Fixture("hour-constructed.json"));
        await harness.FetchAllAsync();
        await harness.FetchAllAsync();
        Assert.Equal(5, harness.Handler.ReceivedRequests.Count);
    }

    [Fact]
    public async Task ASourceThatPublishesNothingNewGivesNoPrices()
    {
        using var harness = CreateHarness(windowHours: 24, maximumHoursPerPoll: 24);
        harness.Handler.Map(HttpMethod.Get, PathOf(NewestHour), Fixture("hour-not-published-constructed.json"));
        for (var hoursAgo = 1; hoursAgo < 24; hoursAgo++)
        {
            var path = PathOf(NewestHour - (hoursAgo * 3600));
            if (hoursAgo < 4)
            {
                harness.Handler.MapStatus(HttpMethod.Get, path, HttpStatusCode.NotFound);
            }
            else
            {
                harness.Handler.Map(HttpMethod.Get, path, Fixture("hour-constructed.json"));
            }
        }

        Assert.Empty(await harness.FetchAllAsync());
    }

    [Fact]
    public async Task AnOldHourThatIsGoneDoesNotHoldBackTheNewest()
    {
        using var harness = CreateHarness(windowHours: 2);
        harness.Handler.Map(HttpMethod.Get, PathOf(NewestHour), Fixture("hour-constructed.json"));
        harness.Handler.MapStatus(HttpMethod.Get, PathOf(NewestHour - 3600), HttpStatusCode.NotFound);

        Assert.Equal(4, (await harness.FetchAllAsync()).Count);
    }

    [Fact]
    public async Task TooManyRequestsPauses()
    {
        using var harness = CreateHarness(windowHours: 1);
        harness.Handler.MapStatus(HttpMethod.Get, PathOf(NewestHour), HttpStatusCode.TooManyRequests);

        await Assert.ThrowsAsync<ConnectorPausedException>(() => harness.FetchAllAsync());
        Assert.Single(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task SwitchedOffConnectorSendsNoRequest()
    {
        using var harness = CreateHarness(windowHours: 1, enabled: false);

        Assert.Empty(await harness.FetchAllAsync());
        Assert.Empty(harness.Handler.ReceivedRequests);
    }

    /// <summary>Both connectors with the configuration the site ships.</summary>
    private static ServiceProvider CreateShippedProvider(string connectorName, RecordedResponseHandler handler)
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Configuration");
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(folder, "Ingestion.Shared.json"), optional: false)
            .AddJsonFile(Path.Combine(folder, "Ingestion.PathOfExile.json"), optional: false)
            .AddJsonFile(Path.Combine(folder, "Ingestion.PathOfExile2.json"), optional: false)
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddPathOfExileConnector(configuration).AddPathOfExile2Connector(configuration);
        services.AddHttpClient(connectorName).ConfigurePrimaryHttpMessageHandler(() => handler);
        return services.BuildServiceProvider();
    }

    private static string PathOf(long hour) => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"/api/currency-exchange/{hour}");

    private static string Fixture(string name) => FixturePath.For("PathOfExile", name);

    private static ConnectorTestHarness<PathOfExileConnector> CreateHarness(int windowHours, bool enabled = true, int maximumHoursPerPoll = 2) =>
        ConnectorTestHarness.Create<PathOfExileConnector>(
            (services, configuration) => services.AddPathOfExileConnector(configuration),
            new Dictionary<string, string?>
            {
                ["Connectors:PathOfExile:Enabled"] = enabled ? "true" : "false",
                ["Connectors:PathOfExile:WindowHours"] = windowHours.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["Connectors:PathOfExile:MaximumHoursPerPoll"] = maximumHoursPerPoll.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["Connectors:PathOfExile:RateLimit:TokenLimit"] = "100",
            });
}
