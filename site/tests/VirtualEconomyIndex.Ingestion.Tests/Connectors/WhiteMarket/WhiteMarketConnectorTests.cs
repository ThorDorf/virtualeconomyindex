using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Ingestion.Connectors.WhiteMarket;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.WhiteMarket;

public sealed class WhiteMarketConnectorTests
{
    private const string PricePath = "/v1/prices/730.json";
    private const string FixtureFileName = "prices-730-documentation-example.json";

    private static ConnectorTestHarness<WhiteMarketConnector> CreateHarness(bool enabled = true)
    {
        Dictionary<string, string?> overrides = new()
        {
            ["Connectors:WhiteMarket:Enabled"] = enabled ? "true" : "false",
        };

        return ConnectorTestHarness.Create<WhiteMarketConnector>(
            (services, configuration) => services.AddWhiteMarketConnector(configuration),
            overrides);
    }

    private static ConnectorTestHarness<WhiteMarketConnector> CreateHarnessWithFixture()
    {
        ConnectorTestHarness<WhiteMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, PricePath, FixturePath.For("WhiteMarket", FixtureFileName));
        return harness;
    }

    private static async Task<WhiteMarketParseResult> ParseTextAsync(string json)
    {
        using MemoryStream stream = new(Encoding.UTF8.GetBytes(json));
        return await WhiteMarketResponseParser.ParseAsync(stream, DateTime.UtcNow, CancellationToken.None);
    }

    [Fact]
    public async Task NormalResponseYieldsOneObservationPerMarketHashName()
    {
        using ConnectorTestHarness<WhiteMarketConnector> harness = CreateHarnessWithFixture();

        List<MarketplaceObservation> observations = await harness.FetchAllAsync();

        Assert.Equal(
            ["AK-47 | Redline (Field-Tested)", "★ Karambit | Doppler (Factory New)", "Sticker | 龍王 (Holo) | Katowice 2014", "M4A1-S | Hyper Beast (Field-Tested)"],
            observations.Select(observation => observation.MarketHashName));
        Assert.All(observations, observation => Assert.Equal("USD", observation.CurrencyCode));
    }

    [Fact]
    public async Task EmptyResponseYieldsNothingAndSkipsNoRows()
    {
        WhiteMarketParseResult result = await ParseTextAsync("[]");

        Assert.Empty(result.Observations);
        Assert.Equal(0, result.SkippedRowCount);
    }

    [Fact]
    public async Task MalformedRowsAreSkippedAndCounted()
    {
        using FileStream stream = File.OpenRead(FixturePath.For("WhiteMarket", FixtureFileName));

        WhiteMarketParseResult result = await WhiteMarketResponseParser.ParseAsync(stream, DateTime.UtcNow, CancellationToken.None);

        Assert.Equal(4, result.Observations.Count);
        Assert.Equal(2, result.SkippedRowCount);
    }

    [Fact]
    public async Task TooManyRequestsIsNotRetriedAndPauses()
    {
        using ConnectorTestHarness<WhiteMarketConnector> harness = CreateHarness();
        harness.Handler.MapStatus(HttpMethod.Get, PricePath, HttpStatusCode.TooManyRequests);

        await Assert.ThrowsAsync<ConnectorPausedException>(() => harness.FetchAllAsync());

        Assert.Single(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task SwitchedOffConnectorSendsNoRequest()
    {
        using ConnectorTestHarness<WhiteMarketConnector> harness = CreateHarness(enabled: false);
        harness.Handler.Map(HttpMethod.Get, PricePath, FixturePath.For("WhiteMarket", FixtureFileName));

        List<MarketplaceObservation> observations = await harness.FetchAllAsync();

        Assert.Empty(observations);
        Assert.Empty(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task PriceAsStringAndAsNumberBothParse()
    {
        WhiteMarketParseResult result = await ParseTextAsync(
            """[{"market_hash_name":"Alpha","price":"1.5"},{"market_hash_name":"Bravo","price":1.5}]""");

        Assert.Equal(0, result.SkippedRowCount);
        Assert.Equal([1.5m, 1.5m], result.Observations.Select(observation => observation.LowestPrice));
    }

    [Fact]
    public async Task NonAsciiNameIsKeptExactly()
    {
        using ConnectorTestHarness<WhiteMarketConnector> harness = CreateHarnessWithFixture();

        List<MarketplaceObservation> observations = await harness.FetchAllAsync();

        Assert.Contains(observations, observation => observation.MarketHashName == "★ Karambit | Doppler (Factory New)");
        Assert.Contains(observations, observation => observation.MarketHashName == "Sticker | 龍王 (Holo) | Katowice 2014");
    }

    [Fact]
    public async Task TheRecordedFileGivesDollarPricesAndTheCheapestPhaseOfADoppler()
    {
        using ConnectorTestHarness<WhiteMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, PricePath, FixturePath.For("WhiteMarket", "prices-730-recorded-2026-12-22.json"));

        List<MarketplaceObservation> observations = await harness.FetchAllAsync();

        Assert.Equal(3, observations.Count);
        MarketplaceObservation rifle = Assert.Single(observations, observation => observation.MarketHashName == "AK-47 | Redline (Field-Tested)");
        Assert.Equal((23.960m, 3101), (rifle.LowestPrice, rifle.Quantity));
        MarketplaceObservation knife = Assert.Single(observations, observation => observation.MarketHashName == "★ Butterfly Knife | Doppler (Factory New)");
        Assert.Equal((1794.630m, 246), (knife.LowestPrice, knife.Quantity));
    }

    [Fact]
    public async Task PriceIsInDollarsAsStatedInTheFixture()
    {
        using ConnectorTestHarness<WhiteMarketConnector> harness = CreateHarnessWithFixture();

        // The documentation says "price value in USD" and does not state the unit; this test pins the major-unit
        // reading that data sources section 2.0 requires. Confirm against the public site on the first live run.
        MarketplaceObservation redline = (await harness.FetchAllAsync())
            .Single(observation => observation.MarketHashName == "AK-47 | Redline (Field-Tested)");

        Assert.Equal(12.34m, redline.LowestPrice);
    }

    [Fact]
    public async Task CurrencyIsUsdAndPricesAreNotConverted()
    {
        using ConnectorTestHarness<WhiteMarketConnector> harness = CreateHarnessWithFixture();

        List<MarketplaceObservation> observations = await harness.FetchAllAsync();

        // The export carries no currency per row; every price is United States dollars and is stored unchanged.
        MarketplaceObservation karambit = observations.Single(observation => observation.MarketHashName.StartsWith("★ Karambit", StringComparison.Ordinal));
        Assert.Equal("USD", karambit.CurrencyCode);
        Assert.Equal(987.65m, karambit.LowestPrice);
    }

    [Fact]
    public async Task DuplicateNameIsMergedToLowestPriceAndSummedQuantity()
    {
        using ConnectorTestHarness<WhiteMarketConnector> harness = CreateHarnessWithFixture();

        MarketplaceObservation redline = (await harness.FetchAllAsync())
            .Single(observation => observation.MarketHashName == "AK-47 | Redline (Field-Tested)");

        Assert.Equal(12.34m, redline.LowestPrice);
        Assert.Equal(61, redline.Quantity);
        Assert.Equal("https://white.market/market/730/ak-47-redline-field-tested", redline.ListingUrl);
    }

    [Fact]
    public async Task NullPriceStaysNullWithItsQuantity()
    {
        using ConnectorTestHarness<WhiteMarketConnector> harness = CreateHarnessWithFixture();

        MarketplaceObservation sticker = (await harness.FetchAllAsync())
            .Single(observation => observation.MarketHashName.StartsWith("Sticker |", StringComparison.Ordinal));

        Assert.Null(sticker.LowestPrice);
        Assert.Equal(0, sticker.Quantity);
    }

    [Fact]
    public void FragmentSwitchesTheConnectorOnAndDeclaresEveryKey()
    {
        string fragmentPath = Path.Combine(AppContext.BaseDirectory, "Configuration", "Ingestion.WhiteMarket.json");
        IConfiguration configuration = new ConfigurationBuilder()
            .AddJsonFile(fragmentPath, optional: false)
            .Build();

        ConnectorOptions options = configuration.GetSection("Connectors:WhiteMarket").Get<ConnectorOptions>()!;
        Assert.True(options.Enabled);
        Assert.Equal("https://export.white.market/", options.BaseAddress);
        Assert.Equal(900, options.PollingIntervalSeconds);

        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(fragmentPath));
        JsonElement root = document.RootElement;
        AssertHasKeys(root.GetProperty("Connectors").GetProperty("WhiteMarket"),
            "Enabled", "DisplayEnabled", "BaseAddress", "PollingIntervalSeconds", "RateLimit", "MaximumItemsPerCycle",
            "IncludeInReferencePrice", "PriceBasis", "AttributionText", "TermsUrl", "TermsReviewedOnDate");
        AssertHasKeys(root.GetProperty("Marketplaces").GetProperty("WhiteMarket"),
            "Name", "Slug", "WebsiteUrl", "MarketplaceType", "QuoteCurrencyCode", "Fees", "ListingUrlTemplate", "AffiliateUrlTemplate", "AffiliateEnabled");
        AssertHasKeys(root.GetProperty("Jobs").GetProperty("ConnectorPollingJob").GetProperty("WhiteMarket"),
            "Enabled", "IntervalSeconds");
    }

    private static void AssertHasKeys(JsonElement element, params string[] keys)
    {
        foreach (string key in keys)
        {
            Assert.True(element.TryGetProperty(key, out _), $"The fragment is missing the key {key}.");
        }
    }
}
