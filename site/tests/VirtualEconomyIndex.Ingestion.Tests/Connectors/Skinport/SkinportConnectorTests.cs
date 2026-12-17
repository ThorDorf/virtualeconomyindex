using System.Net;
using System.Text.Json;
using VirtualEconomyIndex.Ingestion.Connectors.Skinport;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.Skinport;

public sealed class SkinportConnectorTests
{
    private const string ConnectorName = "Skinport";
    private const string ItemsPath = "/v1/items";
    private const string ExpectedPathAndQuery = "/v1/items?app_id=730&currency=USD&tradable=false";

    private static readonly string[] ConfigurationKeys =
    [
        "Enabled",
        "DisplayEnabled",
        "BaseAddress",
        "PollingIntervalSeconds",
        "RateLimit:TokenLimit",
        "RateLimit:TokensPerPeriod",
        "RateLimit:PeriodSeconds",
        "MaximumItemsPerCycle",
        "IncludeInReferencePrice",
        "PriceBasis",
        "AttributionText",
        "TermsUrl",
        "TermsReviewedOnDate",
    ];

    [Fact]
    public async Task DocumentedExampleYieldsOneObservationPerDistinctName()
    {
        using ConnectorTestHarness<SkinportConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, ItemsPath, FixturePath.For(ConnectorName, "items-documentation-example.json"));

        List<MarketplaceObservation> observations = await harness.FetchAllAsync();

        Assert.Equal(
            ["AK-47 | Aquamarine Revenge (Battle-Scarred)", "★ Talon Knife | Doppler (Minimal Wear)", "Glock-18 | Fade (Factory New)"],
            observations.Select(observation => observation.MarketHashName).ToArray());
        Assert.All(observations, observation => Assert.Equal(harness.TimeProvider.GetUtcNow().UtcDateTime, observation.ObservedAtUtc));
    }

    [Fact]
    public async Task RequestPathAndQueryMatchTheDocumentedEndpoint()
    {
        using ConnectorTestHarness<SkinportConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, ItemsPath, FixturePath.For(ConnectorName, "items-documentation-example.json"));

        await harness.FetchAllAsync();

        HttpRequestMessage request = Assert.Single(harness.Handler.ReceivedRequests);
        Assert.Equal(ExpectedPathAndQuery, request.RequestUri!.PathAndQuery);
        Assert.Contains(request.Headers.AcceptEncoding, value => value.Value == "br");
    }

    [Fact]
    public async Task EmptyResponseYieldsNoObservations()
    {
        string emptyFile = Path.Combine(Path.GetTempPath(), $"skinport-empty-{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(emptyFile, "[]");
        try
        {
            using ConnectorTestHarness<SkinportConnector> harness = CreateHarness();
            harness.Handler.Map(HttpMethod.Get, ItemsPath, emptyFile);

            List<MarketplaceObservation> observations = await harness.FetchAllAsync();

            Assert.Empty(observations);
        }
        finally
        {
            File.Delete(emptyFile);
        }
    }

    [Fact]
    public async Task HttpTooManyRequestsSendsExactlyOneRequestAndPauses()
    {
        using ConnectorTestHarness<SkinportConnector> harness = CreateHarness();
        harness.Handler.MapStatus(HttpMethod.Get, ItemsPath, HttpStatusCode.TooManyRequests);

        await Assert.ThrowsAsync<ConnectorPausedException>(() => harness.FetchAllAsync());

        Assert.Single(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task PriceUnitIsDollarsForAKnownItem()
    {
        using ConnectorTestHarness<SkinportConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, ItemsPath, FixturePath.For(ConnectorName, "items-documentation-example.json"));

        List<MarketplaceObservation> observations = await harness.FetchAllAsync();

        MarketplaceObservation observation = observations.Single(item => item.MarketHashName == "AK-47 | Aquamarine Revenge (Battle-Scarred)");
        Assert.Equal(22m, observation.LowestPrice);
        Assert.Equal(34.62m, observation.MedianPrice);
        Assert.Equal(15, observation.Quantity);
        Assert.Equal("USD", observation.CurrencyCode);
        Assert.Equal("https://skinport.com/item/ak-47-aquamarine-revenge-battle-scarred", observation.ListingUrl);
        Assert.Null(observation.HighestBuyOrderPrice);
        Assert.Null(observation.SalesCountLast24Hours);
        Assert.Null(observation.ExternalItemIdentifier);
    }

    [Fact]
    public async Task RowsWithTheSameNameAreMergedToTheLowestPrice()
    {
        using ConnectorTestHarness<SkinportConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, ItemsPath, FixturePath.For(ConnectorName, "items-documentation-example.json"));

        List<MarketplaceObservation> observations = await harness.FetchAllAsync();

        MarketplaceObservation observation = observations.Single(item => item.MarketHashName == "Glock-18 | Fade (Factory New)");
        Assert.Equal(1400.5m, observation.LowestPrice);
        Assert.Equal(4, observation.Quantity);
        Assert.Equal(1450m, observation.MedianPrice);
    }

    [Fact]
    public async Task ZeroQuantityGivesNullPrice()
    {
        using ConnectorTestHarness<SkinportConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, ItemsPath, FixturePath.For(ConnectorName, "items-documentation-example.json"));

        List<MarketplaceObservation> observations = await harness.FetchAllAsync();

        MarketplaceObservation observation = observations.Single(item => item.MarketHashName == "★ Talon Knife | Doppler (Minimal Wear)");
        Assert.Null(observation.LowestPrice);
        Assert.Equal(0, observation.Quantity);
    }

    [Fact]
    public void FragmentLoadsWithKillSwitchOffAndEveryKeyPresent()
    {
        string fragmentPath = Path.Combine(AppContext.BaseDirectory, "Configuration", "Ingestion.Skinport.json");
        Assert.True(File.Exists(fragmentPath), $"The fragment is not in the output folder: {fragmentPath}");

        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(fragmentPath));
        JsonElement connector = document.RootElement.GetProperty("Connectors").GetProperty(ConnectorName);

        Assert.False(connector.GetProperty("Enabled").GetBoolean());
        foreach (string key in ConfigurationKeys)
        {
            JsonElement current = connector;
            foreach (string part in key.Split(':'))
            {
                Assert.True(current.TryGetProperty(part, out current), $"Missing key Connectors:{ConnectorName}:{key}");
            }
        }

        JsonElement marketplace = document.RootElement.GetProperty("Marketplaces").GetProperty(ConnectorName);
        Assert.Equal("skinport", marketplace.GetProperty("Slug").GetString());
        Assert.True(marketplace.TryGetProperty("Fees", out _));
        Assert.True(document.RootElement.GetProperty("Jobs").GetProperty("ConnectorPollingJob").TryGetProperty(ConnectorName, out _));
    }

    private static ConnectorTestHarness<SkinportConnector> CreateHarness() =>
        ConnectorTestHarness.Create<SkinportConnector>(
            (services, configuration) => services.AddSkinportConnector(configuration),
            new Dictionary<string, string?>());
}
