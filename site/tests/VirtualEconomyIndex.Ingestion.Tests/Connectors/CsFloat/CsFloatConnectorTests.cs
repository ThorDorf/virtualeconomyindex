using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Ingestion.Connectors.CsFloat;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.CsFloat;

public sealed class CsFloatConnectorTests
{
    private const string PriceListPath = "/api/v1/listings/price-list";
    private const string FixtureFileName = "price-list-2026-12-22.json";
    private const decimal CentsPerDollar = 100m;

    private static ConnectorTestHarness<CsFloatConnector> CreateHarness(bool enabled = true)
    {
        Dictionary<string, string?> overrides = new()
        {
            ["Connectors:CsFloat:Enabled"] = enabled ? "true" : "false",
        };

        return ConnectorTestHarness.Create<CsFloatConnector>(
            (services, configuration) => services.AddCsFloatConnector(configuration),
            overrides);
    }

    private static ConnectorTestHarness<CsFloatConnector> CreateHarnessWithFixture(bool enabled = true)
    {
        ConnectorTestHarness<CsFloatConnector> harness = CreateHarness(enabled);
        harness.Handler.Map(HttpMethod.Get, PriceListPath, FixturePath.For("CsFloat", FixtureFileName));
        return harness;
    }

    private static async Task<CsFloatParseResult> ParseTextAsync(string json)
    {
        using MemoryStream stream = new(Encoding.UTF8.GetBytes(json));
        return await CsFloatResponseParser.ParseAsync(stream, CentsPerDollar, DateTime.UtcNow, CancellationToken.None);
    }

    [Fact]
    public async Task OneRequestYieldsOneObservationPerMarketHashName()
    {
        using ConnectorTestHarness<CsFloatConnector> harness = CreateHarnessWithFixture();

        List<MarketplaceObservation> observations = await harness.FetchAllAsync();

        Assert.Single(harness.Handler.ReceivedRequests);
        Assert.Equal(50, observations.Count);
        Assert.Equal(50, observations.Select(observation => observation.MarketHashName).Distinct().Count());
        Assert.All(observations, observation => Assert.Equal("USD", observation.CurrencyCode));
        Assert.All(observations, observation => Assert.Equal(ConnectorTestHarness.StartTime.UtcDateTime, observation.ObservedAtUtc));
    }

    [Theory]
    [InlineData("Recoil Case", "0.18", 19068)]
    [InlineData("AK-47 | Redline (Field-Tested)", "22.82", 3532)]
    [InlineData("★ Karambit | Doppler (Factory New)", "1059.99", 743)]
    public async Task CentsAreDividedByOneHundred(string marketHashName, string expectedDollars, int expectedQuantity)
    {
        using ConnectorTestHarness<CsFloatConnector> harness = CreateHarnessWithFixture();

        MarketplaceObservation observation = (await harness.FetchAllAsync())
            .Single(candidate => candidate.MarketHashName == marketHashName);

        Assert.Equal(decimal.Parse(expectedDollars, CultureInfo.InvariantCulture), observation.LowestPrice);
        Assert.Equal(expectedQuantity, observation.Quantity);
    }

    [Fact]
    public async Task NonAsciiNameIsKeptExactly()
    {
        using ConnectorTestHarness<CsFloatConnector> harness = CreateHarnessWithFixture();

        Assert.Contains(await harness.FetchAllAsync(), observation => observation.MarketHashName == "M4A4 | 龍王 (Dragon King) (Battle-Scarred)");
    }

    [Fact]
    public async Task EmptyListYieldsNothingAndSkipsNoRows()
    {
        CsFloatParseResult result = await ParseTextAsync("[]");

        Assert.Empty(result.Observations);
        Assert.Equal(0, result.SkippedRowCount);
    }

    [Fact]
    public async Task MalformedRowsAreSkippedAndCounted()
    {
        CsFloatParseResult result = await ParseTextAsync(
            """[1,null,{"quantity":1,"min_price":5},{"market_hash_name":"Alpha","quantity":1,"min_price":"five"},{"market_hash_name":"Bravo","quantity":2,"min_price":-5},{"market_hash_name":"Charlie","quantity":2,"min_price":150}]""");

        MarketplaceObservation observation = Assert.Single(result.Observations);
        Assert.Equal("Charlie", observation.MarketHashName);
        Assert.Equal(1.5m, observation.LowestPrice);
        Assert.Equal(5, result.SkippedRowCount);
    }

    [Fact]
    public async Task NothingListedMeansNoPrice()
    {
        CsFloatParseResult result = await ParseTextAsync("""[{"market_hash_name":"Alpha","quantity":0,"min_price":150}]""");

        MarketplaceObservation observation = Assert.Single(result.Observations);
        Assert.Null(observation.LowestPrice);
        Assert.Equal(0, observation.Quantity);
    }

    [Fact]
    public async Task DuplicateNameIsMergedToLowestPriceAndSummedQuantity()
    {
        CsFloatParseResult result = await ParseTextAsync(
            """[{"market_hash_name":"Alpha","quantity":2,"min_price":300},{"market_hash_name":"Alpha","quantity":3,"min_price":250},{"market_hash_name":"Alpha","quantity":0,"min_price":1}]""");

        MarketplaceObservation observation = Assert.Single(result.Observations);
        Assert.Equal(2.5m, observation.LowestPrice);
        Assert.Equal(5, observation.Quantity);
    }

    [Theory]
    [InlineData("""{"code":1,"message":"you need to be logged in to search listings"}""")]
    [InlineData("<html>Just a moment</html>")]
    [InlineData("""[{"market_hash_name":"Alpha","quantity":2,"min_pr""")]
    public async Task ResponseThatIsNotACompleteListFailsThePoll(string body)
    {
        await Assert.ThrowsAsync<HttpRequestException>(() => ParseTextAsync(body));
    }

    [Fact]
    public async Task TooManyRequestsIsNotRetriedAndPauses()
    {
        using ConnectorTestHarness<CsFloatConnector> harness = CreateHarness();
        harness.Handler.MapStatus(HttpMethod.Get, PriceListPath, HttpStatusCode.TooManyRequests);

        await Assert.ThrowsAsync<ConnectorPausedException>(() => harness.FetchAllAsync());

        Assert.Single(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task SwitchedOffConnectorSendsNoRequest()
    {
        using ConnectorTestHarness<CsFloatConnector> harness = CreateHarnessWithFixture(enabled: false);

        Assert.Empty(await harness.FetchAllAsync());
        Assert.Empty(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public void FragmentSwitchesTheConnectorOnAndDeclaresEveryKey()
    {
        string fragmentPath = Path.Combine(AppContext.BaseDirectory, "Configuration", "Ingestion.CsFloat.json");
        IConfiguration configuration = new ConfigurationBuilder().AddJsonFile(fragmentPath, optional: false).Build();

        ConnectorOptions options = configuration.GetSection("Connectors:CsFloat").Get<ConnectorOptions>()!;
        Assert.True(options.Enabled);
        Assert.Equal("https://csfloat.com/", options.BaseAddress);
        Assert.Equal(options.PollingIntervalSeconds, configuration.GetValue<int>("Jobs:ConnectorPollingJob:CsFloat:IntervalSeconds"));
        Assert.False(configuration.GetValue<bool>("Marketplaces:CsFloat:AffiliateEnabled"));

        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(fragmentPath));
        JsonElement root = document.RootElement;
        AssertHasKeys(root.GetProperty("Connectors").GetProperty("CsFloat"),
            "Enabled", "DisplayEnabled", "BaseAddress", "PollingIntervalSeconds", "RateLimit", "MaximumItemsPerCycle",
            "IncludeInReferencePrice", "PriceBasis", "AttributionText", "TermsUrl", "TermsReviewedOnDate", "PriceDivisor");
        Assert.False(root.GetProperty("Connectors").GetProperty("CsFloat").TryGetProperty("ApiKey", out _));
        AssertHasKeys(root.GetProperty("Marketplaces").GetProperty("CsFloat"),
            "Name", "Slug", "WebsiteUrl", "MarketplaceType", "QuoteCurrencyCode", "Fees", "AffiliateUrlTemplate", "AffiliateEnabled");
    }

    private static void AssertHasKeys(JsonElement element, params string[] keys)
    {
        foreach (string key in keys)
        {
            Assert.True(element.TryGetProperty(key, out _), $"The fragment is missing the key {key}.");
        }
    }
}
