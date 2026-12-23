using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Ingestion.Connectors.MarketCsgo;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.MarketCsgo;

public sealed class MarketCsgoConnectorTests
{
    private const string PricePath = "/api/v2/prices/USD.json";
    private const string FixtureFileName = "prices-usd-documentation-example.json";

    private static ConnectorTestHarness<MarketCsgoConnector> CreateHarness(bool enabled = true)
    {
        Dictionary<string, string?> overrides = new()
        {
            ["Connectors:MarketCsgo:Enabled"] = enabled ? "true" : "false",
        };

        return ConnectorTestHarness.Create<MarketCsgoConnector>(
            (services, configuration) => services.AddMarketCsgoConnector(configuration),
            overrides);
    }

    private static ConnectorTestHarness<MarketCsgoConnector> CreateHarnessWithFixture()
    {
        ConnectorTestHarness<MarketCsgoConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, PricePath, FixturePath.For("MarketCsgo", FixtureFileName));
        return harness;
    }

    private static async Task<MarketCsgoParseResult> ParseTextAsync(string json)
    {
        using MemoryStream stream = new(Encoding.UTF8.GetBytes(json));
        return await MarketCsgoResponseParser.ParseAsync(stream, DateTime.UtcNow, CancellationToken.None);
    }

    [Fact]
    public async Task NormalResponseYieldsOneObservationPerMarketHashName()
    {
        using ConnectorTestHarness<MarketCsgoConnector> harness = CreateHarnessWithFixture();

        List<MarketplaceObservation> observations = await harness.FetchAllAsync();

        // 50 items, one number-typed row and one merged duplicate; two malformed rows are skipped.
        Assert.Equal(52, observations.Count);
        Assert.Equal(observations.Count, observations.Select(observation => observation.MarketHashName).Distinct().Count());
        Assert.All(observations, observation => Assert.Equal("USD", observation.CurrencyCode));
        Assert.All(observations, observation => Assert.Equal(ConnectorTestHarness.StartTime.UtcDateTime, observation.ObservedAtUtc));
    }

    [Fact]
    public async Task AnotherGameIsReadFromItsOwnSiteAndLinksThere()
    {
        using ConnectorTestHarness<MarketCsgoConnector> harness = CreateHarnessWithFixture();

        List<MarketplaceObservation> observations = await harness.FetchAllAsync(
            new ConnectorFetchContext("rust", "252490", ConnectorTestHarness.StartTime.UtcDateTime, [], ResumeCursor: null));

        Assert.Equal("rust.tm", Assert.Single(harness.Handler.ReceivedRequests).RequestUri!.Host);
        Assert.All(observations, observation => Assert.Equal("https://rust.tm/", observation.ListingUrl));
    }

    [Fact]
    public async Task EmptyResponseYieldsNothingAndSkipsNoRows()
    {
        MarketCsgoParseResult result = await ParseTextAsync("""{"success":true,"time":1,"currency":"USD","items":[]}""");

        Assert.Empty(result.Observations);
        Assert.Equal(0, result.SkippedRowCount);
    }

    [Fact]
    public async Task MalformedRowsAreSkippedAndCounted()
    {
        using FileStream stream = File.OpenRead(FixturePath.For("MarketCsgo", FixtureFileName));

        MarketCsgoParseResult result = await MarketCsgoResponseParser.ParseAsync(stream, DateTime.UtcNow, CancellationToken.None);

        Assert.Equal(52, result.Observations.Count);
        Assert.Equal(2, result.SkippedRowCount);
    }

    [Fact]
    public async Task ScalarAndArrayElementsInItemsAreSkippedAndCounted()
    {
        MarketCsgoParseResult result = await ParseTextAsync(
            """{"success":true,"currency":"USD","items":[1,[2,3],"x",{"market_hash_name":"Alpha","price":"1.5","volume":2}]}""");

        Assert.Single(result.Observations);
        Assert.Equal(3, result.SkippedRowCount);
    }

    [Fact]
    public async Task TooManyRequestsIsNotRetriedAndPauses()
    {
        using ConnectorTestHarness<MarketCsgoConnector> harness = CreateHarness();
        harness.Handler.MapStatus(HttpMethod.Get, PricePath, HttpStatusCode.TooManyRequests);

        await Assert.ThrowsAsync<ConnectorPausedException>(() => harness.FetchAllAsync());

        Assert.Single(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task SwitchedOffConnectorSendsNoRequest()
    {
        using ConnectorTestHarness<MarketCsgoConnector> harness = CreateHarness(enabled: false);
        harness.Handler.Map(HttpMethod.Get, PricePath, FixturePath.For("MarketCsgo", FixtureFileName));

        List<MarketplaceObservation> observations = await harness.FetchAllAsync();

        Assert.Empty(observations);
        Assert.Empty(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task SuccessFalseFailsThePoll()
    {
        await Assert.ThrowsAsync<HttpRequestException>(
            () => ParseTextAsync("""{"success":false,"error":"nope","items":[]}"""));
    }

    [Fact]
    public async Task CurrencyOtherThanDollarsIsPassedThroughWithoutConversion()
    {
        MarketCsgoParseResult result = await ParseTextAsync(
            """{"success":true,"time":1,"currency":"RUB","items":[{"market_hash_name":"Alpha","volume":3,"price":"1000.500"}]}""");

        MarketplaceObservation observation = Assert.Single(result.Observations);
        Assert.Equal("RUB", observation.CurrencyCode);
        Assert.Equal(1000.5m, observation.LowestPrice);
    }

    [Fact]
    public async Task PriceIsInDollarsAsStatedInTheFixture()
    {
        using ConnectorTestHarness<MarketCsgoConnector> harness = CreateHarnessWithFixture();

        MarketplaceObservation doctor = (await harness.FetchAllAsync())
            .Single(observation => observation.MarketHashName == "'The Doctor' Romanov | Sabre");

        Assert.Equal(7.941m, doctor.LowestPrice);
        Assert.Equal(65, doctor.Quantity);
        Assert.Null(doctor.SalesCountLast24Hours);
        Assert.Equal("USD", doctor.CurrencyCode);
    }

    [Fact]
    public async Task PriceStringWithDecimalPointParsesUnderAnyCulture()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("da-DK");

            MarketCsgoParseResult result = await ParseTextAsync(
                """{"success":true,"currency":"USD","items":[{"market_hash_name":"Alpha","volume":"2","price":"1234.567"}]}""");

            MarketplaceObservation observation = Assert.Single(result.Observations);
            Assert.Equal(1234.567m, observation.LowestPrice);
            Assert.Equal(2, observation.Quantity);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public async Task PriceAsStringAndAsNumberBothParse()
    {
        MarketCsgoParseResult result = await ParseTextAsync(
            """{"success":true,"items":[{"market_hash_name":"Alpha","price":"1.5"},{"market_hash_name":"Bravo","price":1.5}]}""");

        Assert.Equal(0, result.SkippedRowCount);
        Assert.Equal([1.5m, 1.5m], result.Observations.Select(observation => observation.LowestPrice));
    }

    [Fact]
    public async Task DuplicateNameIsMergedToLowestPriceAndSummedQuantity()
    {
        using ConnectorTestHarness<MarketCsgoConnector> harness = CreateHarnessWithFixture();

        MarketplaceObservation duplicate = (await harness.FetchAllAsync())
            .Single(observation => observation.MarketHashName == "Duplicate Name");

        Assert.Equal(2.5m, duplicate.LowestPrice);
        Assert.Equal(12, duplicate.Quantity);
    }

    [Fact]
    public async Task NonAsciiNameIsKeptExactly()
    {
        using ConnectorTestHarness<MarketCsgoConnector> harness = CreateHarnessWithFixture();

        MarketplaceObservation sticker = (await harness.FetchAllAsync())
            .Single(observation => observation.MarketHashName == "Sticker | 龍王 (Holo) | Katowice 2014");

        Assert.Equal(0, sticker.Quantity);
    }

    [Fact]
    public async Task ResponseLargerThanTheReadBufferParses()
    {
        StringBuilder builder = new("""{"success":true,"currency":"USD","items":[""");
        for (int index = 0; index < 3000; index++)
        {
            builder.Append(CultureInfo.InvariantCulture, $$"""{"market_hash_name":"Item {{index}}","volume":1,"price":"1.250"},""");
        }

        builder.Append("""{"market_hash_name":"Last","volume":1,"price":"2.000"}]}""");

        MarketCsgoParseResult result = await ParseTextAsync(builder.ToString());

        Assert.Equal(3001, result.Observations.Count);
        Assert.Equal(0, result.SkippedRowCount);
    }

    [Fact]
    public void AffiliateIsDisabledInTheFragment()
    {
        IConfiguration configuration = LoadFragment(out _);

        Assert.False(configuration.GetValue<bool>("Marketplaces:MarketCsgo:AffiliateEnabled"));
        Assert.Equal(string.Empty, configuration["Marketplaces:MarketCsgo:AffiliateUrlTemplate"]);
    }

    [Fact]
    public void FragmentSwitchesTheConnectorOnAndDeclaresEveryKey()
    {
        IConfiguration configuration = LoadFragment(out string fragmentPath);

        ConnectorOptions options = configuration.GetSection("Connectors:MarketCsgo").Get<ConnectorOptions>()!;
        Assert.True(options.Enabled);
        Assert.Equal("https://market.csgo.com/", options.BaseAddress);
        Assert.Equal(600, options.PollingIntervalSeconds);
        Assert.Equal("Prices from Market.CSGO", options.AttributionText);

        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(fragmentPath));
        JsonElement root = document.RootElement;
        AssertHasKeys(root.GetProperty("Connectors").GetProperty("MarketCsgo"),
            "Enabled", "DisplayEnabled", "BaseAddress", "PollingIntervalSeconds", "RateLimit", "MaximumItemsPerCycle",
            "IncludeInReferencePrice", "PriceBasis", "AttributionText", "TermsUrl", "TermsReviewedOnDate");
        AssertHasKeys(root.GetProperty("Marketplaces").GetProperty("MarketCsgo"),
            "Name", "Slug", "WebsiteUrl", "MarketplaceType", "QuoteCurrencyCode", "Fees", "AffiliateUrlTemplate", "AffiliateEnabled");
        AssertHasKeys(root.GetProperty("Jobs").GetProperty("ConnectorPollingJob").GetProperty("MarketCsgo"),
            "Enabled", "IntervalSeconds");
        Assert.Equal(600, root.GetProperty("Jobs").GetProperty("ConnectorPollingJob").GetProperty("MarketCsgo").GetProperty("IntervalSeconds").GetInt32());
    }

    private static IConfiguration LoadFragment(out string fragmentPath)
    {
        fragmentPath = Path.Combine(AppContext.BaseDirectory, "Configuration", "Ingestion.MarketCsgo.json");
        return new ConfigurationBuilder().AddJsonFile(fragmentPath, optional: false).Build();
    }

    private static void AssertHasKeys(JsonElement element, params string[] keys)
    {
        foreach (string key in keys)
        {
            Assert.True(element.TryGetProperty(key, out _), $"The fragment is missing the key {key}.");
        }
    }
}
