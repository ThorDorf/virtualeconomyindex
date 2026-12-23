using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Ingestion.Connectors.Waxpeer;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.Waxpeer;

public sealed class WaxpeerConnectorTests
{
    private const string PricePath = "/v1/prices?game=csgo";
    private const string FixtureFileName = "prices-documentation-example.json";

    private static ConnectorTestHarness<WaxpeerConnector> CreateHarness(bool enabled = true)
    {
        Dictionary<string, string?> overrides = new()
        {
            ["Connectors:Waxpeer:Enabled"] = enabled ? "true" : "false",
        };

        return ConnectorTestHarness.Create<WaxpeerConnector>(
            (services, configuration) => services.AddWaxpeerConnector(configuration),
            overrides);
    }

    private static ConnectorTestHarness<WaxpeerConnector> CreateHarnessWithFixture()
    {
        ConnectorTestHarness<WaxpeerConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, PricePath, FixturePath.For("Waxpeer", FixtureFileName));
        return harness;
    }

    private static async Task<WaxpeerParseResult> ParseTextAsync(string json, decimal divisor = 1000m)
    {
        using MemoryStream stream = new(Encoding.UTF8.GetBytes(json));
        return await WaxpeerResponseParser.ParseAsync(stream, divisor, DateTime.UtcNow, CancellationToken.None);
    }

    [Fact]
    public async Task NormalResponseYieldsOneObservationPerMarketHashName()
    {
        using ConnectorTestHarness<WaxpeerConnector> harness = CreateHarnessWithFixture();

        List<MarketplaceObservation> observations = await harness.FetchAllAsync();

        Assert.Equal(50, observations.Count);
        Assert.Equal(observations.Count, observations.Select(observation => observation.MarketHashName).Distinct().Count());
        Assert.All(observations, observation => Assert.Equal("USD", observation.CurrencyCode));
        Assert.Contains(observations, observation => observation.MarketHashName == "★ Karambit | Doppler (Factory New)");
    }

    [Fact]
    public async Task EmptyResponseYieldsNothingAndSkipsNoRows()
    {
        WaxpeerParseResult result = await ParseTextAsync("""{"success":true,"items":[]}""");

        Assert.Empty(result.Observations);
        Assert.Equal(0, result.SkippedRowCount);
    }

    [Fact]
    public async Task MalformedRowsAreSkippedAndCounted()
    {
        WaxpeerParseResult result = await ParseTextAsync(
            """{"success":true,"items":[{"name":"Alpha","min":1000,"count":2},{"name":42,"min":1,"count":1},{"name":"Bravo","min":"n/a","count":1},"text"]}""");

        Assert.Equal(["Alpha"], result.Observations.Select(observation => observation.MarketHashName));
        Assert.Equal(3, result.SkippedRowCount);
    }

    [Fact]
    public async Task TooManyRequestsIsNotRetriedAndPauses()
    {
        using ConnectorTestHarness<WaxpeerConnector> harness = CreateHarness();
        harness.Handler.MapStatus(HttpMethod.Get, PricePath, HttpStatusCode.TooManyRequests);

        await Assert.ThrowsAsync<ConnectorPausedException>(() => harness.FetchAllAsync());

        Assert.Single(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task SwitchedOffConnectorSendsNoRequest()
    {
        using ConnectorTestHarness<WaxpeerConnector> harness = CreateHarness(enabled: false);
        harness.Handler.Map(HttpMethod.Get, PricePath, FixturePath.For("Waxpeer", FixtureFileName));

        List<MarketplaceObservation> observations = await harness.FetchAllAsync();

        Assert.Empty(observations);
        Assert.Empty(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task PriceIsPinnedToDollarsUsingTheSettledDivisor()
    {
        using ConnectorTestHarness<WaxpeerConnector> harness = CreateHarnessWithFixture();

        // The documentation states integers where 1000 = 1 dollar, so 12340 is 12.34 dollars.
        MarketplaceObservation redline = (await harness.FetchAllAsync())
            .Single(observation => observation.MarketHashName == "AK-47 | Redline (Field-Tested)");

        Assert.Equal(12.34m, redline.LowestPrice);
        Assert.Equal(57, redline.Quantity);
    }

    [Fact]
    public async Task DivisorOfOneKeepsPricesAsTheyAre()
    {
        WaxpeerParseResult result = await ParseTextAsync("""{"success":true,"items":[{"name":"Alpha","min":12.4,"count":1}]}""", divisor: 1m);

        Assert.Equal(12.4m, result.Observations.Single().LowestPrice);
    }

    [Fact]
    public async Task CurrencyIsUsdAndPricesAreNotConverted()
    {
        using ConnectorTestHarness<WaxpeerConnector> harness = CreateHarnessWithFixture();

        // The list carries no currency per row; every price is United States dollars and is only divided by the unit.
        MarketplaceObservation karambit = (await harness.FetchAllAsync())
            .Single(observation => observation.MarketHashName.StartsWith("★ Karambit", StringComparison.Ordinal));

        Assert.Equal("USD", karambit.CurrencyCode);
        Assert.Equal(937.999m, karambit.LowestPrice);
    }

    [Fact]
    public async Task DuplicateNameIsMergedToLowestPriceAndSummedQuantity()
    {
        WaxpeerParseResult result = await ParseTextAsync(
            """{"success":true,"items":[{"name":"Alpha","min":5000,"count":2},{"name":"Alpha","min":4000,"count":3}]}""");

        MarketplaceObservation alpha = Assert.Single(result.Observations);
        Assert.Equal(4m, alpha.LowestPrice);
        Assert.Equal(5, alpha.Quantity);
    }

    [Fact]
    public async Task ZeroCountGivesNullPrice()
    {
        using ConnectorTestHarness<WaxpeerConnector> harness = CreateHarnessWithFixture();

        MarketplaceObservation sticker = (await harness.FetchAllAsync())
            .Single(observation => observation.MarketHashName.StartsWith("Sticker |", StringComparison.Ordinal));

        Assert.Null(sticker.LowestPrice);
        Assert.Equal(0, sticker.Quantity);
    }

    [Fact]
    public async Task SuccessFalseFailsThePoll()
    {
        using ConnectorTestHarness<WaxpeerConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, PricePath, FixturePath.For("Waxpeer", "prices-success-false.json"));

        await Assert.ThrowsAsync<HttpRequestException>(() => harness.FetchAllAsync());
    }

    [Fact]
    public void SteamPriceIsNeverRead()
    {
        Assembly assembly = typeof(WaxpeerConnector).Assembly;
        string[] typeNames = ["WaxpeerConnector", "WaxpeerOptions", "WaxpeerResponseParser", "WaxpeerPriceRow", "WaxpeerParseResult"];

        foreach (string typeName in typeNames)
        {
            Type type = assembly.GetType($"VirtualEconomyIndex.Ingestion.Connectors.Waxpeer.{typeName}", throwOnError: true)!;
            MemberInfo[] members = type.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
            Assert.DoesNotContain(members, member => member.Name.Contains("Steam", StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void FragmentSwitchesTheConnectorOnAndDeclaresEveryKey()
    {
        string fragmentPath = Path.Combine(AppContext.BaseDirectory, "Configuration", "Ingestion.Waxpeer.json");
        IConfiguration configuration = new ConfigurationBuilder()
            .AddJsonFile(fragmentPath, optional: false)
            .Build();

        ConnectorOptions options = configuration.GetSection("Connectors:Waxpeer").Get<ConnectorOptions>()!;
        Assert.True(options.Enabled);
        Assert.Equal("https://api.waxpeer.com/", options.BaseAddress);
        Assert.Equal(600, options.PollingIntervalSeconds);
        Assert.Equal(1000, configuration.GetSection("Connectors:Waxpeer").Get<WaxpeerOptions>()!.PriceDivisor);

        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(fragmentPath));
        JsonElement root = document.RootElement;
        AssertHasKeys(root.GetProperty("Connectors").GetProperty("Waxpeer"),
            "Enabled", "DisplayEnabled", "BaseAddress", "PollingIntervalSeconds", "RateLimit", "MaximumItemsPerCycle",
            "IncludeInReferencePrice", "PriceBasis", "AttributionText", "TermsUrl", "TermsReviewedOnDate", "PriceDivisor");
        AssertHasKeys(root.GetProperty("Marketplaces").GetProperty("Waxpeer"),
            "Name", "Slug", "WebsiteUrl", "MarketplaceType", "QuoteCurrencyCode", "Fees", "ListingUrlTemplate", "GameListingUrlTemplates", "AffiliateUrlTemplate", "AffiliateEnabled");
        AssertHasKeys(root.GetProperty("Jobs").GetProperty("ConnectorPollingJob").GetProperty("Waxpeer"),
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
