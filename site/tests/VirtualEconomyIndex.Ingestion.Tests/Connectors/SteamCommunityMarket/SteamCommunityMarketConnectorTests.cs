using System.Globalization;
using System.Net;
using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Ingestion.Connectors.SteamCommunityMarket;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.SteamCommunityMarket;

public sealed class SteamCommunityMarketConnectorTests : IDisposable
{
    private const string ConnectorName = "SteamCommunityMarket";
    private const string OverviewPrefix = "/market/priceoverview/?appid=730&currency=1&market_hash_name=";
    private const string PricedFixture = "price-overview-documentation-example.json";
    private const string NothingListedFixture = "price-overview-nothing-listed-documentation-example.json";
    private const string EuroFixture = "price-overview-euro-documentation-example.json";
    private const string Redline = "AK-47 | Redline (Field-Tested)";
    private const string Knife = "★ StatTrak™ Butterfly Knife | Fade (Factory New)";
    private const string Asiimov = "AWP | Asiimov (Field-Tested)";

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
    public async Task EveryRequestedNameIsAskedOnceAndYieldsOneObservation()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, OverviewPrefix, Fixture(PricedFixture));

        List<MarketplaceObservation> observations = await harness.FetchAllAsync(Context(harness, null, Redline, Knife));

        Assert.Equal([Redline, Knife], observations.Select(observation => observation.MarketHashName));
        Assert.All(observations, observation =>
        {
            Assert.Equal("USD", observation.CurrencyCode);
            Assert.Null(observation.Quantity);
            Assert.Null(observation.HighestBuyOrderPrice);
            Assert.Equal(1234, observation.SalesCountLast24Hours);
            Assert.Equal(ConnectorTestHarness.StartTime.UtcDateTime, observation.ObservedAtUtc);
            Assert.True(MarketplaceObservationValidator.IsValid(observation, out _));
        });
        Assert.Equal("1|2027-01-01T12:00:00.0000000Z", observations[0].NextResumeCursor);
        Assert.Equal("done|2027-01-01T12:00:00.0000000Z", observations[1].NextResumeCursor);
        Assert.Equal(2, harness.Handler.ReceivedRequests.Count);
        Assert.EndsWith(Uri.EscapeDataString(Knife), harness.Handler.ReceivedRequests[1].RequestUri!.AbsoluteUri, StringComparison.Ordinal);
        Assert.Equal($"https://steamcommunity.com/market/listings/730/{Uri.EscapeDataString(Redline)}", observations[0].ListingUrl);
    }

    [Fact]
    public async Task DollarTextWithThousandsSeparatorsIsPinnedToItsPrice()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, OverviewPrefix, Fixture(PricedFixture));

        MarketplaceObservation observation = Assert.Single(await harness.FetchAllAsync(Context(harness, null, Knife)));

        Assert.Equal(1234.56m, observation.LowestPrice);
        Assert.Equal(1230.00m, observation.MedianPrice);
    }

    [Theory]
    [InlineData("$0.03", "0.03")]
    [InlineData("$1,234.56", "1234.56")]
    [InlineData("$12.10 USD", "12.10")]
    public void DollarTextIsRead(string text, string expected)
    {
        Assert.True(SteamCommunityMarketResponseParser.TryReadDollars(text, out decimal? amount));
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), amount);
    }

    [Theory]
    [InlineData("12,34€")]
    [InlineData("CDN$ 12.34")]
    [InlineData("A$ 12.34")]
    [InlineData("12.34")]
    [InlineData("$")]
    [InlineData("$0.00")]
    [InlineData("$-1.00")]
    [InlineData("USD")]
    public void AnyOtherTextIsRejected(string text)
    {
        Assert.False(SteamCommunityMarketResponseParser.TryReadDollars(text, out decimal? amount));
        Assert.Null(amount);
    }

    [Fact]
    public async Task AnItemWithNothingListedHasANullPrice()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, OverviewPrefix, Fixture(NothingListedFixture));

        MarketplaceObservation observation = Assert.Single(await harness.FetchAllAsync(Context(harness, null, Redline)));

        Assert.Equal(Redline, observation.MarketHashName);
        Assert.Null(observation.LowestPrice);
        Assert.True(MarketplaceObservationValidator.IsValid(observation, out _));
    }

    [Fact]
    public async Task FailedAndUnreadableAnswersAreDroppedByTheJobAndKeepThePassMoving()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        harness.Handler
            .Map(HttpMethod.Get, OverviewPrefix + Uri.EscapeDataString(Redline), Fixture(PricedFixture))
            .Map(HttpMethod.Get, OverviewPrefix + Uri.EscapeDataString(Asiimov), WriteTemporary("failed.json", """{"success":false}"""))
            .Map(HttpMethod.Get, OverviewPrefix + Uri.EscapeDataString(Knife), Fixture(EuroFixture));

        List<MarketplaceObservation> observations = await harness.FetchAllAsync(Context(harness, null, Redline, Knife, Asiimov));

        Assert.Equal([true, false, false], observations.Select(observation => MarketplaceObservationValidator.IsValid(observation, out _)));
        Assert.StartsWith("done|", observations[^1].NextResumeCursor, StringComparison.Ordinal);
    }

    [Fact]
    public void ResponsesAreReadAsAPriceAFailureOrMalformed()
    {
        Assert.Same(SteamCommunityMarketPrice.Malformed, SteamCommunityMarketResponseParser.Parse("<html>"));
        Assert.Same(SteamCommunityMarketPrice.Malformed, SteamCommunityMarketResponseParser.Parse("null"));
        Assert.Same(SteamCommunityMarketPrice.Malformed, SteamCommunityMarketResponseParser.Parse("""{"success":true,"lowest_price":"12,34€"}"""));
        Assert.Same(SteamCommunityMarketPrice.Malformed, SteamCommunityMarketResponseParser.Parse("""{"success":true,"lowest_price":"$1.00","volume":"many"}"""));
        Assert.Same(SteamCommunityMarketPrice.Unsuccessful, SteamCommunityMarketResponseParser.Parse("""{"success":false}"""));
    }

    [Fact]
    public async Task UnknownNamesAnsweredWithStatus500AreNotRetriedAndDoNotStopTheOthers()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        string[] unknown = ["C 1", "C 2", "C 3", "C 4", "C 5", "C 6"];
        harness.Handler
            .Map(HttpMethod.Get, OverviewPrefix + "C", WriteTemporary("unknown.json", """{"success":false}"""), HttpStatusCode.InternalServerError)
            .Map(HttpMethod.Get, OverviewPrefix + "Z", Fixture(PricedFixture));

        List<MarketplaceObservation> observations = await harness.FetchAllAsync(Context(harness, null, [.. unknown, "Z 1"]));

        Assert.Equal(7, harness.Handler.ReceivedRequests.Count);
        Assert.Equal(1234.56m, observations[^1].LowestPrice);
        Assert.StartsWith("done|", observations[^1].NextResumeCursor, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheCursorKeepsItsPlaceWhenTheJobOrdersTheNamesDifferently()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, OverviewPrefix, Fixture(PricedFixture));

        List<MarketplaceObservation> observations = await harness.FetchAllAsync(Context(harness, $"1|{TimeText(harness, TimeSpan.FromHours(-1))}", Asiimov, Knife, Redline));

        Assert.Equal([Asiimov, Knife], observations.Select(observation => observation.MarketHashName));
    }

    [Fact]
    public async Task OutageFailsTheRunInsteadOfErasingPrices()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, OverviewPrefix, WriteTemporary("outage.html", "<html>Service error</html>"), HttpStatusCode.InternalServerError);

        await Assert.ThrowsAsync<HttpRequestException>(() => AdvanceUntilDoneAsync(harness, harness.FetchAllAsync(Context(harness, null, Redline))));
    }

    [Fact]
    public async Task PassResumesAfterTheCursor()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, OverviewPrefix, Fixture(PricedFixture));
        string passStart = TimeText(harness, TimeSpan.FromHours(-2));

        List<MarketplaceObservation> observations = await harness.FetchAllAsync(Context(harness, $"2|{passStart}", Redline, Knife, Asiimov));

        MarketplaceObservation observation = Assert.Single(observations);
        Assert.Equal(Knife, observation.MarketHashName);
        Assert.Equal($"done|{passStart}", observation.NextResumeCursor);
    }

    [Fact]
    public async Task CursorBeyondAShorterListStartsANewPass()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, OverviewPrefix, Fixture(PricedFixture));

        List<MarketplaceObservation> observations = await harness.FetchAllAsync(Context(harness, $"5|{TimeText(harness, TimeSpan.FromHours(-2))}", Redline));

        Assert.Equal($"done|{TimeText(harness, TimeSpan.Zero)}", Assert.Single(observations).NextResumeCursor);
    }

    [Fact]
    public async Task FinishedPassSendsNothingUntilTheIntervalHasPassed()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, OverviewPrefix, Fixture(PricedFixture));

        Assert.Empty(await harness.FetchAllAsync(Context(harness, $"done|{TimeText(harness, TimeSpan.FromSeconds(-14399))}", Redline)));
        Assert.Empty(harness.Handler.ReceivedRequests);

        Assert.Single(await harness.FetchAllAsync(Context(harness, $"done|{TimeText(harness, TimeSpan.FromSeconds(-14400))}", Redline)));
        Assert.Single(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task EmptyListSendsNothing()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();

        Assert.Empty(await harness.FetchAllAsync());
        Assert.Empty(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task TooManyRequestsEndsTheRunAndKeepsTheCursor()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        harness.Handler
            .Map(HttpMethod.Get, OverviewPrefix + Uri.EscapeDataString(Redline), Fixture(PricedFixture))
            .MapStatus(HttpMethod.Get, OverviewPrefix + Uri.EscapeDataString(Knife), HttpStatusCode.TooManyRequests);

        List<MarketplaceObservation> observations = [];
        ConnectorPausedException exception = await Assert.ThrowsAsync<ConnectorPausedException>(async () =>
        {
            await foreach (MarketplaceObservation observation in harness.Connector.FetchAsync(Context(harness, null, Redline, Knife), CancellationToken.None))
            {
                observations.Add(observation);
            }
        });

        Assert.Equal(429, exception.StatusCode);
        Assert.Equal(harness.TimeProvider.GetUtcNow().UtcDateTime.AddSeconds(1800), exception.ResumeAtUtc);
        string cursor = Assert.Single(observations).NextResumeCursor!;
        Assert.StartsWith("1|", cursor, StringComparison.Ordinal);
        Assert.Equal(2, harness.Handler.ReceivedRequests.Count);

        // While paused, the next run sends nothing.
        await Assert.ThrowsAsync<ConnectorPausedException>(() => harness.FetchAllAsync(Context(harness, cursor, Redline, Knife)));
        Assert.Equal(2, harness.Handler.ReceivedRequests.Count);
    }

    [Fact]
    public async Task NoCookieHeaderIsEverSent()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Get, OverviewPrefix, Fixture(PricedFixture));

        await harness.FetchAllAsync(Context(harness, null, Redline, Knife));

        Assert.All(harness.Handler.ReceivedRequests, request =>
        {
            Assert.False(request.Headers.Contains("Cookie"));
            Assert.False(request.Headers.Contains("Authorization"));
            Assert.Equal("steamcommunity.com", request.RequestUri!.Host);
        });
    }

    [Fact]
    public void FragmentIsSwitchedOnAtASlowRate()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Configuration", $"Ingestion.{ConnectorName}.json");
        IConfiguration configuration = new ConfigurationBuilder().AddJsonFile(path, optional: false).Build();
        IConfigurationSection connector = configuration.GetSection($"Connectors:{ConnectorName}");

        Assert.True(connector.GetValue<bool>("Enabled"));
        Assert.True(connector.GetValue<bool>("DisplayEnabled"));
        Assert.True(connector.GetValue<bool>("IncludeInReferencePrice"));
        Assert.Equal("BuyerPays", connector["PriceBasis"]);
        Assert.Equal(200, connector.GetValue<int>("MaximumItemsPerCycle"));
        Assert.Equal(14400, connector.GetValue<int>("PollingIntervalSeconds"));
        Assert.Equal(1, connector.GetValue<int>("RateLimit:TokensPerPeriod"));
        Assert.Equal(6, connector.GetValue<int>("RateLimit:PeriodSeconds"));
        Assert.Equal(1800, connector.GetValue<int>("Backoff:InitialPauseSeconds"));
        Assert.All(["BaseAddress", "AttributionText", "TermsUrl", "TermsReviewedOnDate"], key => Assert.False(string.IsNullOrEmpty(connector[key]), key));

        IConfigurationSection marketplace = configuration.GetSection($"Marketplaces:{ConnectorName}");
        Assert.All(["Name", "Slug", "WebsiteUrl", "MarketplaceType", "QuoteCurrencyCode"], key => Assert.False(string.IsNullOrEmpty(marketplace[key]), key));
        Assert.Equal("SteamExact", marketplace["Fees:FeeModel"]);
        Assert.Equal(15m, marketplace.GetValue<decimal>("Fees:SellerFeePercent"));
        Assert.False(marketplace.GetValue<bool>("AffiliateEnabled"));

        IConfigurationSection job = configuration.GetSection($"Jobs:ConnectorPollingJob:{ConnectorName}");
        Assert.True(job.GetValue<bool>("Enabled"));
        Assert.Equal(300, job.GetValue<int>("IntervalSeconds"));
        Assert.Equal(45, job.GetValue<int>("TimeoutSeconds"));
    }

    private ConnectorTestHarness<SteamCommunityMarketConnector> CreateHarness()
    {
        ConnectorTestHarness<SteamCommunityMarketConnector> harness = ConnectorTestHarness.Create<SteamCommunityMarketConnector>(
            (services, configuration) => services.AddSteamCommunityMarketConnector(configuration),
            new Dictionary<string, string?>());
        disposables.Add(harness);
        return harness;
    }

    /// <summary>The retry delay runs on the fake clock, so a test of a failing response moves the clock while it waits.</summary>
    private static async Task<List<MarketplaceObservation>> AdvanceUntilDoneAsync(
        ConnectorTestHarness<SteamCommunityMarketConnector> harness,
        Task<List<MarketplaceObservation>> fetching)
    {
        for (int step = 0; step < 1000 && !fetching.IsCompleted; step++)
        {
            harness.TimeProvider.Advance(TimeSpan.FromMilliseconds(500));
            await Task.Delay(1);
        }

        return await fetching.WaitAsync(TimeSpan.FromSeconds(10));
    }

    private static ConnectorFetchContext Context(ConnectorTestHarness<SteamCommunityMarketConnector> harness, string? resumeCursor, params string[] marketHashNames) =>
        new("cs2", "730", harness.TimeProvider.GetUtcNow().UtcDateTime, marketHashNames, resumeCursor);

    private static string TimeText(ConnectorTestHarness<SteamCommunityMarketConnector> harness, TimeSpan offset) =>
        harness.TimeProvider.GetUtcNow().UtcDateTime.Add(offset).ToString("O", CultureInfo.InvariantCulture);

    private static string Fixture(string fileName) => FixturePath.For(ConnectorName, fileName);

    private string WriteTemporary(string fileName, string content)
    {
        string path = Path.Combine(temporaryFolder, fileName);
        File.WriteAllText(path, content);
        return path;
    }
}
