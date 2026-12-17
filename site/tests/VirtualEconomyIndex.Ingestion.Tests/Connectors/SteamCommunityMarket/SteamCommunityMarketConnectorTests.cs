using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Ingestion.Connectors.SteamCommunityMarket;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.SteamCommunityMarket;

public sealed class SteamCommunityMarketConnectorTests : IDisposable
{
    private const string ConnectorName = "SteamCommunityMarket";
    private const string PagePrefix = "/market/search/render/?appid=730&norender=1&start=";
    private const string PageFixture = "search-render-page-documentation-example.json";
    private const string ShortPageFixture = "search-render-short-page-documentation-example.json";
    private const string LastPageFixture = "search-render-last-page-documentation-example.json";

    private readonly string temporaryFolder = Directory.CreateTempSubdirectory("steam-fixtures-").FullName;
    private readonly List<IDisposable> disposables = [];

    public void Dispose()
    {
        foreach (IDisposable disposable in disposables)
        {
            disposable.Dispose();
        }

        Directory.Delete(temporaryFolder, recursive: true);
    }

    [Fact]
    public async Task NormalResponseYieldsOneObservationPerRowWithTheNextCursor()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness(pageSize: 50);
        harness.Handler.Map(HttpMethod.Get, $"{PagePrefix}0&", Fixture(PageFixture));

        List<MarketplaceObservation> observations = await TakeAsync(harness, count: 50);

        Assert.Equal(50, observations.Count);
        Assert.All(observations, observation =>
        {
            Assert.Equal("USD", observation.CurrencyCode);
            Assert.Equal(ConnectorTestHarness.StartTime.UtcDateTime, observation.ObservedAtUtc);
            Assert.Equal(DateTimeKind.Utc, observation.ObservedAtUtc.Kind);
            Assert.Null(observation.HighestBuyOrderPrice);
            Assert.Null(observation.MedianPrice);
            Assert.Null(observation.ExternalItemIdentifier);
            Assert.StartsWith("50|2027-01-01T12:00:00.0000000Z", observation.NextResumeCursor, StringComparison.Ordinal);
            Assert.True(MarketplaceObservationValidator.IsValid(observation, out _));
        });
        Assert.Contains(observations, observation => observation.MarketHashName == "★ StatTrak™ Butterfly Knife | Fade (Factory New)");
        MarketplaceObservation nothingListed = observations[3];
        Assert.Null(nothingListed.LowestPrice);
        Assert.Equal(0, nothingListed.Quantity);
        Assert.Single(harness.Handler.ReceivedRequests);
        Assert.Contains("count=50&sort_column=name&sort_dir=asc&currency=1", harness.Handler.ReceivedRequests[0].RequestUri!.Query, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EmptyResponseYieldsNothing()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, $"{PagePrefix}0&", WriteTemporary("empty.json", """{"success":true,"start":0,"pagesize":100,"total_count":0,"results":[]}"""));

        List<MarketplaceObservation> observations = await harness.FetchAllAsync();

        Assert.Empty(observations);
        Assert.Single(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task MalformedRowsAreSkippedAndCounted()
    {
        const string body = """
            {"success":true,"start":0,"pagesize":100,"total_count":6,"results":[
              {"hash_name":"AK-47 | Redline (Field-Tested)","sell_listings":10,"sell_price":1234},
              {"hash_name":"","sell_listings":1,"sell_price":100},
              {"hash_name":"No Price Item","sell_listings":3,"sell_price":null},
              {"hash_name":"Text Price Item","sell_listings":3,"sell_price":"12,34"},
              {"hash_name":"Negative Listings","sell_listings":-1,"sell_price":100},
              {"hash_name":"Sold Out Item","sell_listings":0,"sell_price":0}
            ]}
            """;
        string path = WriteTemporary("malformed.json", body);

        await using FileStream stream = File.OpenRead(path);
        SteamCommunityMarketPage page = await SteamCommunityMarketResponseParser.ParseAsync(stream, ConnectorTestHarness.StartTime.UtcDateTime, CancellationToken.None);

        Assert.Equal(6, page.RawRowCount);
        Assert.Equal(4, page.SkippedRowCount);
        Assert.Equal(["AK-47 | Redline (Field-Tested)", "Sold Out Item"], page.Observations.Select(observation => observation.MarketHashName));
        Assert.Null(page.Observations[1].LowestPrice);

        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, $"{PagePrefix}0&", path);
        Assert.Equal(2, (await harness.FetchAllAsync()).Count);
    }

    [Fact]
    public async Task DuplicateNamesKeepTheLowestPriceAndSumTheQuantities()
    {
        const string body = """
            {"success":true,"start":0,"pagesize":100,"total_count":2,"results":[
              {"hash_name":"Twice","sell_listings":2,"sell_price":500},
              {"hash_name":"Twice","sell_listings":3,"sell_price":400}
            ]}
            """;
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, $"{PagePrefix}0&", WriteTemporary("duplicate.json", body));

        MarketplaceObservation observation = Assert.Single(await harness.FetchAllAsync());

        Assert.Equal(4.00m, observation.LowestPrice);
        Assert.Equal(5, observation.Quantity);
    }

    [Fact]
    public async Task TooManyRequestsSendsOneRequestAndThrowsConnectorPausedException()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        harness.Handler.MapStatus(HttpMethod.Get, PagePrefix, HttpStatusCode.TooManyRequests);

        ConnectorPausedException exception = await Assert.ThrowsAsync<ConnectorPausedException>(() => harness.FetchAllAsync());

        Assert.Equal(ConnectorName, exception.ConnectorName);
        Assert.Equal(429, exception.StatusCode);
        Assert.Equal(harness.TimeProvider.GetUtcNow().UtcDateTime.AddSeconds(1800), exception.ResumeAtUtc);
        Assert.Single(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task TooManyRequestsEndsTheRunAndKeepsTheOffset()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness(pageSize: 50);
        harness.Handler
            .Map(HttpMethod.Get, $"{PagePrefix}0&", Fixture(PageFixture))
            .MapStatus(HttpMethod.Get, $"{PagePrefix}50&", HttpStatusCode.TooManyRequests);

        List<MarketplaceObservation> observations = [];
        await Assert.ThrowsAsync<ConnectorPausedException>(async () =>
        {
            await foreach (MarketplaceObservation observation in harness.Connector.FetchAsync(DefaultContext(harness, resumeCursor: null), CancellationToken.None))
            {
                observations.Add(observation);
            }
        });

        Assert.Equal(50, observations.Count);
        string lastCursor = observations[^1].NextResumeCursor!;
        Assert.StartsWith("50|", lastCursor, StringComparison.Ordinal);
        Assert.Equal(2, harness.Handler.ReceivedRequests.Count);

        // While paused, the next run sends nothing; the cursor still points at offset 50.
        await Assert.ThrowsAsync<ConnectorPausedException>(() => harness.FetchAllAsync(DefaultContext(harness, lastCursor)));
        Assert.Equal(2, harness.Handler.ReceivedRequests.Count);
    }

    [Fact]
    public async Task PassResumesFromTheCursorOffset()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, $"{PagePrefix}14960&", Fixture(LastPageFixture));
        string passStart = harness.TimeProvider.GetUtcNow().UtcDateTime.AddHours(-2).ToString("O", CultureInfo.InvariantCulture);

        List<MarketplaceObservation> observations = await harness.FetchAllAsync(DefaultContext(harness, $"14960|{passStart}"));

        Assert.Equal(40, observations.Count);
        Assert.Single(harness.Handler.ReceivedRequests);
        Assert.Contains("start=14960&", harness.Handler.ReceivedRequests[0].RequestUri!.Query, StringComparison.Ordinal);
        Assert.All(observations, observation => Assert.Equal($"done|{passStart}", observation.NextResumeCursor));
    }

    [Fact]
    public async Task FinishedPassYieldsNothingUntilTheIntervalHasPassed()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, $"{PagePrefix}0&", WriteTemporary("empty-total.json", """{"success":true,"start":0,"pagesize":100,"total_count":0,"results":[]}"""));
        DateTime now = harness.TimeProvider.GetUtcNow().UtcDateTime;

        string recent = now.AddSeconds(-21599).ToString("O", CultureInfo.InvariantCulture);
        Assert.Empty(await harness.FetchAllAsync(DefaultContext(harness, $"done|{recent}")));
        Assert.Empty(harness.Handler.ReceivedRequests);

        string old = now.AddSeconds(-21600).ToString("O", CultureInfo.InvariantCulture);
        await harness.FetchAllAsync(DefaultContext(harness, $"done|{old}"));
        Assert.Single(harness.Handler.ReceivedRequests);
        Assert.Contains("start=0&", harness.Handler.ReceivedRequests[0].RequestUri!.Query, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ShortPageIsRetriedOnceThenAccepted()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, $"{PagePrefix}0&", Fixture(ShortPageFixture));

        List<MarketplaceObservation> observations = await TakeAsync(harness, count: 37);

        Assert.Equal(37, observations.Count);
        Assert.Equal(2, harness.Handler.ReceivedRequests.Count);
        Assert.All(harness.Handler.ReceivedRequests, request => Assert.Contains("start=0&", request.RequestUri!.Query, StringComparison.Ordinal));
        Assert.StartsWith("37|", observations[0].NextResumeCursor, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LastPageBelowThePageSizeIsNotRetried()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, $"{PagePrefix}14960&", Fixture(LastPageFixture));
        string passStart = harness.TimeProvider.GetUtcNow().UtcDateTime.ToString("O", CultureInfo.InvariantCulture);

        await harness.FetchAllAsync(DefaultContext(harness, $"14960|{passStart}"));

        Assert.Single(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task UnsuccessfulResponseEndsTheRunQuietly()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, $"{PagePrefix}0&", WriteTemporary("failed.json", """{"success":false}"""));

        Assert.Empty(await harness.FetchAllAsync());
        Assert.Single(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task NoCookieHeaderIsEverSent()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness(pageSize: 50);
        harness.Handler
            .Map(HttpMethod.Get, $"{PagePrefix}0&", Fixture(PageFixture))
            .Map(HttpMethod.Get, $"{PagePrefix}50&", Fixture(LastPageFixture));

        await TakeAsync(harness, count: 51);

        Assert.True(harness.Handler.ReceivedRequests.Count >= 2);
        Assert.All(harness.Handler.ReceivedRequests, request =>
        {
            Assert.False(request.Headers.Contains("Cookie"));
            Assert.False(request.Headers.Contains("Authorization"));
            Assert.Equal("steamcommunity.com", request.RequestUri!.Host);
        });
    }

    [Fact]
    public async Task CentsAreDividedByOneHundred()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness(pageSize: 50);
        harness.Handler.Map(HttpMethod.Get, $"{PagePrefix}0&", Fixture(PageFixture));

        List<MarketplaceObservation> observations = await TakeAsync(harness, count: 50);

        MarketplaceObservation asiimov = observations.Single(observation => observation.MarketHashName == "AWP | Asiimov (Field-Tested)");
        Assert.Equal(13.99m, asiimov.LowestPrice);
        Assert.Equal(43, asiimov.Quantity);
        Assert.Equal("USD", asiimov.CurrencyCode);
    }

    [Fact]
    public async Task PriceTextInAnotherCurrencyIsNeverReadAndNothingIsConverted()
    {
        const string body = """
            {"success":true,"start":0,"pagesize":100,"total_count":1,"results":[
              {"hash_name":"AK-47 | Redline (Field-Tested)","sell_listings":4,"sell_price":2000,"sell_price_text":"17,00€"}
            ]}
            """;
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, $"{PagePrefix}0&", WriteTemporary("euro-text.json", body));

        MarketplaceObservation observation = Assert.Single(await harness.FetchAllAsync());

        Assert.Equal(20.00m, observation.LowestPrice);
        Assert.Equal("USD", observation.CurrencyCode);
    }

    [Fact]
    public void FragmentHasEnabledFalseAndIncludeInReferencePriceTrue()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Configuration", $"Ingestion.{ConnectorName}.json");
        IConfiguration configuration = new ConfigurationBuilder().AddJsonFile(path, optional: false).Build();
        IConfigurationSection connector = configuration.GetSection($"Connectors:{ConnectorName}");

        Assert.False(connector.GetValue<bool>("Enabled"));
        Assert.True(connector.GetValue<bool>("DisplayEnabled"));
        Assert.True(connector.GetValue<bool>("IncludeInReferencePrice"));

        string[] connectorKeys =
        [
            "Enabled", "DisplayEnabled", "BaseAddress", "PollingIntervalSeconds", "RateLimit:TokenLimit", "RateLimit:TokensPerPeriod",
            "RateLimit:PeriodSeconds", "MaximumItemsPerCycle", "IncludeInReferencePrice", "PriceBasis", "AttributionText", "TermsUrl",
            "TermsReviewedOnDate", "PageSize", "ResumeAfterTooManyRequestsSeconds", "Backoff:InitialPauseSeconds",
        ];
        Assert.All(connectorKeys, key => Assert.True(connector.GetSection(key).Exists(), $"Connectors:{ConnectorName}:{key} is missing."));

        string[] marketplaceKeys =
        [
            "Name", "Slug", "WebsiteUrl", "MarketplaceType", "QuoteCurrencyCode", "Fees:FeeModel", "Fees:SellerFeePercent", "Fees:BuyerFeePercent",
            "Fees:DepositFeePercent", "Fees:WithdrawalFeePercent", "Fees:MinimumFeeAmount", "Fees:VerifiedOnDate", "Fees:SourceUrl",
            "AffiliateUrlTemplate", "AffiliateEnabled",
        ];
        IConfigurationSection marketplace = configuration.GetSection($"Marketplaces:{ConnectorName}");
        Assert.All(marketplaceKeys, key => Assert.True(marketplace.GetSection(key).Exists() || IsNullValued(path, key), $"Marketplaces:{ConnectorName}:{key} is missing."));
        Assert.Equal("SteamExact", marketplace["Fees:FeeModel"]);
        Assert.Equal(15m, marketplace.GetValue<decimal>("Fees:SellerFeePercent"));

        Assert.Equal(300, configuration.GetValue<int>($"Jobs:ConnectorPollingJob:{ConnectorName}:IntervalSeconds"));
        Assert.True(configuration.GetValue<bool>($"Jobs:ConnectorPollingJob:{ConnectorName}:Enabled"));

        Assert.Equal(21600, connector.GetValue<int>("PollingIntervalSeconds"));
        Assert.Equal(15, connector.GetValue<int>("RateLimit:PeriodSeconds"));
        Assert.Equal(1800, connector.GetValue<int>("Backoff:InitialPauseSeconds"));
    }

    [Fact]
    public void FragmentBindsAsConnectorOptionsAndSteamOptions()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Configuration", $"Ingestion.{ConnectorName}.json");
        IConfigurationSection section = new ConfigurationBuilder().AddJsonFile(path, optional: false).Build().GetSection($"Connectors:{ConnectorName}");

        SteamCommunityMarketOptions steam = section.Get<SteamCommunityMarketOptions>()!;
        ConnectorOptions connector = section.Get<ConnectorOptions>()!;

        Assert.Equal(100, steam.PageSize);
        Assert.Equal(1800, steam.ResumeAfterTooManyRequestsSeconds);
        Assert.Equal(PriceBasis.BuyerPays, connector.PriceBasis);
        Assert.Equal(1, connector.RateLimit.TokenLimit);
        Assert.Equal(1800, connector.Backoff.InitialPauseSeconds);
    }

    private static bool IsNullValued(string path, string key)
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement element = document.RootElement.GetProperty("Marketplaces").GetProperty(ConnectorName);
        foreach (string part in key.Split(':'))
        {
            if (!element.TryGetProperty(part, out element))
            {
                return false;
            }
        }

        return element.ValueKind == JsonValueKind.Null;
    }

    private ConnectorTestHarness<SteamCommunityMarketConnector> CreateHarness(int? pageSize = null)
    {
        Dictionary<string, string?> overrides = [];
        if (pageSize is { } size)
        {
            overrides[$"Connectors:{ConnectorName}:PageSize"] = size.ToString(CultureInfo.InvariantCulture);
        }

        ConnectorTestHarness<SteamCommunityMarketConnector> harness = ConnectorTestHarness.Create<SteamCommunityMarketConnector>(
            (services, configuration) => services.AddSteamCommunityMarketConnector(configuration),
            overrides);
        disposables.Add(harness);
        return harness;
    }

    private static ConnectorFetchContext DefaultContext(ConnectorTestHarness<SteamCommunityMarketConnector> harness, string? resumeCursor) =>
        new("cs2", "730", harness.TimeProvider.GetUtcNow().UtcDateTime, [], resumeCursor);

    private static string Fixture(string fileName) => FixturePath.For(ConnectorName, fileName);

    private string WriteTemporary(string fileName, string content)
    {
        string path = Path.Combine(temporaryFolder, fileName);
        File.WriteAllText(path, content);
        return path;
    }

    /// <summary>Reads the first <paramref name="count"/> observations and stops, as the polling job does when its step budget ends.</summary>
    private static async Task<List<MarketplaceObservation>> TakeAsync(ConnectorTestHarness<SteamCommunityMarketConnector> harness, int count)
    {
        List<MarketplaceObservation> observations = [];
        await foreach (MarketplaceObservation observation in harness.Connector.FetchAsync(DefaultContext(harness, resumeCursor: null), CancellationToken.None))
        {
            observations.Add(observation);
            if (observations.Count == count)
            {
                break;
            }
        }

        return observations;
    }
}
