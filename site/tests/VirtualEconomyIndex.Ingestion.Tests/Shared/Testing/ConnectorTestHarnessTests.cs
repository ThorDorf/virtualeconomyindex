using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

public sealed class ConnectorTestHarnessTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("connector-harness-").FullName;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public async Task ReturnsTheObservationsOfAThreeRowFixture()
    {
        string fixture = Path.Combine(folder, "items.json");
        File.WriteAllText(fixture, """
            [
              {"name":"AK-47 | Redline (Field-Tested)","price":"12.50","quantity":4},
              {"name":"AWP | Asiimov (Field-Tested)","price":"45.00","quantity":2},
              {"name":"Glock-18 | Fade (Factory New)","price":"1500.25","quantity":1}
            ]
            """);
        using ConnectorTestHarness<DummyConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, "/v1/items", fixture);

        List<MarketplaceObservation> observations = await harness.FetchAllAsync();

        Assert.Equal(3, observations.Count);
        Assert.Equal("AWP | Asiimov (Field-Tested)", observations[1].MarketHashName);
        Assert.Equal(1500.25m, observations[2].LowestPrice);
        Assert.All(observations, observation => Assert.Equal(harness.TimeProvider.GetUtcNow().UtcDateTime, observation.ObservedAtUtc));
        Assert.Single(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task UnmappedUrlFailsWithTheUrlInTheMessage()
    {
        using ConnectorTestHarness<DummyConnector> harness = CreateHarness();

        InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(() => harness.FetchAllAsync());

        Assert.Contains("https://api.dummy.test/v1/items", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DefaultContextIsCounterStrike2WithSourceGameKey730()
    {
        string fixture = Path.Combine(folder, "items.json");
        File.WriteAllText(fixture, "[]");
        using ConnectorTestHarness<DummyConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, "/v1/items", fixture);

        await harness.FetchAllAsync();

        Assert.Equal("cs2", harness.Connector.LastContext?.GameSlug);
        Assert.Equal("730", harness.Connector.LastContext?.SourceGameKey);
    }

    [Fact]
    public void ClockIsFixedAt2027_01_01Noon()
    {
        using ConnectorTestHarness<DummyConnector> harness = CreateHarness();

        Assert.Equal(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero), harness.TimeProvider.GetUtcNow());
    }

    [Fact]
    public async Task HarnessSuppliesTheRateLimitSoTheCallerNeedsNone()
    {
        string connectorName = DummyConnector.StaticConnectorName;
        string fixture = Path.Combine(folder, "items.json");
        File.WriteAllText(fixture, "[]");
        using ConnectorTestHarness<DummyConnector> harness = ConnectorTestHarness.Create<DummyConnector>(
            DummyConnector.Register,
            new Dictionary<string, string?>
            {
                [$"Connectors:{connectorName}:BaseAddress"] = "https://api.dummy.test/v1/",
                [$"Connectors:{connectorName}:PollingIntervalSeconds"] = "300",
            });
        harness.Handler.Map(HttpMethod.Get, "/v1/items", fixture);

        for (int request = 0; request < 50; request++)
        {
            await harness.FetchAllAsync();
        }

        Assert.Equal(50, harness.Handler.ReceivedRequests.Count);
    }

    [Fact]
    public void FixturePathPointsUnderTheOutputFolder()
    {
        string path = FixturePath.For("Skinport", "items-2027-01-01.json");

        Assert.Equal(
            Path.Combine(AppContext.BaseDirectory, "Connectors", "Skinport", "Fixtures", "items-2027-01-01.json"),
            path);
    }

    private static ConnectorTestHarness<DummyConnector> CreateHarness()
    {
        string connectorName = DummyConnector.StaticConnectorName;
        return ConnectorTestHarness.Create<DummyConnector>(
            DummyConnector.Register,
            new Dictionary<string, string?>
            {
                [$"Connectors:{connectorName}:BaseAddress"] = "https://api.dummy.test/v1/",
                [$"Connectors:{connectorName}:PollingIntervalSeconds"] = "300",
            });
    }

    /// <summary>A connector defined only for this test file: GET items, three-field rows.</summary>
    private sealed class DummyConnector(IHttpClientFactory httpClientFactory, TimeProvider timeProvider)
        : IMarketplaceConnector, INamedConnector
    {
        public static string StaticConnectorName => "Dummy";

        public string ConnectorName => StaticConnectorName;

        public ConnectorCapabilities Capabilities { get; } = new(ReturnsCompleteSnapshot: true, RequiresItemList: false);

        public ConnectorFetchContext? LastContext { get; private set; }

        public static void Register(IServiceCollection services, IConfiguration configuration) =>
            services.AddMarketplaceConnector<DummyConnector>(configuration);

        public async IAsyncEnumerable<MarketplaceObservation> FetchAsync(
            ConnectorFetchContext context,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            LastContext = context;
            using HttpClient client = httpClientFactory.CreateClient(ConnectorName);
            using HttpResponseMessage response = await client.GetAsync(new Uri("items", UriKind.Relative), cancellationToken);
            response.EnsureSuccessStatusCode();
            await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            DateTime observedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
            await foreach (JsonElement row in JsonSerializer.DeserializeAsyncEnumerable<JsonElement>(stream, cancellationToken: cancellationToken))
            {
                yield return new MarketplaceObservation(
                    MarketHashName: row.GetProperty("name").GetString()!,
                    ExternalItemIdentifier: null,
                    LowestPrice: decimal.Parse(row.GetProperty("price").GetString()!, CultureInfo.InvariantCulture),
                    CurrencyCode: "USD",
                    Quantity: row.GetProperty("quantity").GetInt32(),
                    MedianPrice: null,
                    HighestBuyOrderPrice: null,
                    SalesCountLast24Hours: null,
                    ListingUrl: null,
                    ObservedAtUtc: observedAtUtc,
                    NextResumeCursor: null);
            }
        }
    }
}
