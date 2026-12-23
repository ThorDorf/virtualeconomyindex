using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSec.Cryptography;
using VirtualEconomyIndex.Ingestion.Connectors.DMarket;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.DMarket;

public sealed class DMarketConnectorTests : IDisposable
{
    private const string ConnectorName = "DMarket";
    private const string PricesPath = "/marketplace-api/v1/aggregated-prices";
    private const string PricesFixture = "aggregated-prices-documentation-example.json";
    private const string Redline = "AK-47 | Redline (Field-Tested)";
    private const string Asiimov = "AWP | Asiimov (Field-Tested)";

    // A key pair made for these tests from the bytes 1 to 32; it belongs to no account.
    private const string Seed = "0102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f20";
    private const string PublicKeyText = "79b5562e8fe654f94078b112e8a98ba7901f853ae695bed7e0e3910bad049664";

    private readonly string temporaryFolder = Directory.CreateTempSubdirectory("dmarket-fixtures-").FullName;
    private readonly List<IDisposable> disposables = [];
    private readonly List<string> receivedBodies = [];
    private readonly RecordingLoggerProvider logs = new();

    public void Dispose()
    {
        disposables.ForEach(disposable => disposable.Dispose());
        logs.Dispose();
        Directory.Delete(temporaryFolder, recursive: true);
    }

    [Fact]
    public async Task RowsBecomeObservationsAndTheMalformedRowIsSkipped()
    {
        ConnectorTestHarness<DMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Post, PricesPath, Fixture(PricesFixture));

        List<MarketplaceObservation> prices = PricesOf(await harness.FetchAllAsync(Context(harness, null, Redline, Asiimov)));

        Assert.Equal(3, prices.Count);
        Assert.Equal((Redline, 30.45m, 28.10m, 212, "USD"), (prices[0].MarketHashName, prices[0].LowestPrice, prices[0].HighestBuyOrderPrice, prices[0].Quantity, prices[0].CurrencyCode));
        Assert.Equal((null, 99.00m, 0), (prices[1].LowestPrice, prices[1].HighestBuyOrderPrice, prices[1].Quantity));
        Assert.Equal((0.04m, "EUR"), (prices[2].LowestPrice, prices[2].CurrencyCode));
        Assert.Equal($"https://dmarket.com/ingame-items/item-list/csgo-skins?title={Uri.EscapeDataString(Redline)}", prices[0].ListingUrl);
    }

    [Fact]
    public async Task ParserMergesRowsOfOneTitleAndRefusesAnAnswerWithoutTheList()
    {
        using MemoryStream twoRows = new(Encoding.UTF8.GetBytes(
            """{"aggregatedPrices":[{"title":"Knife","offerBestPrice":{"Currency":"USD","Amount":"900"},"offerCount":"2"},{"title":"Knife","offerBestPrice":{"Currency":"USD","Amount":"700"},"offerCount":"3"},7]}"""));

        (IReadOnlyList<DMarketPrice> prices, int skippedRowCount) = await DMarketResponseParser.ParseAsync(twoRows, 100, CancellationToken.None);

        Assert.Equal(new DMarketPrice("Knife", 7m, null, 5, "USD"), Assert.Single(prices));
        Assert.Equal(1, skippedRowCount);
        using MemoryStream noList = new("{}"u8.ToArray());
        await Assert.ThrowsAsync<HttpRequestException>(() => DMarketResponseParser.ParseAsync(noList, 100, CancellationToken.None));
    }

    [Fact]
    public async Task TitlesAreSentInBatchesAndTheCursorFollowsEachBatch()
    {
        ConnectorTestHarness<DMarketConnector> harness = CreateHarness(("Connectors:DMarket:BatchSize", "2"));
        harness.Handler.Map(HttpMethod.Post, PricesPath, WriteTemporary("empty.json", """{"aggregatedPrices":[],"nextCursor":""}"""));

        List<MarketplaceObservation> observations = await harness.FetchAllAsync(Context(harness, null, "C", "A", "B"));

        Assert.Equal([["A", "B"], ["C"]], RequestedTitles());
        Assert.Equal(["2|2027-01-01T12:00:00.0000000Z", "done|2027-01-01T12:00:00.0000000Z"], observations.Select(observation => observation.NextResumeCursor));
        Assert.All(observations, observation => Assert.False(MarketplaceObservationValidator.IsValid(observation, out _)));
        using JsonDocument body = JsonDocument.Parse(receivedBodies[0]);
        Assert.Equal("2", body.RootElement.GetProperty("limit").GetString());
        Assert.Equal("a8db", body.RootElement.GetProperty("filter").GetProperty("game").GetString());
    }

    [Fact]
    public async Task AStepStopsAfterItsLargestNumberOfBatchesAndTheLastPriceCarriesTheCursor()
    {
        ConnectorTestHarness<DMarketConnector> harness = CreateHarness(("Connectors:DMarket:BatchSize", "1"), ("Connectors:DMarket:MaximumBatchesPerStep", "2"));
        harness.Handler.Map(HttpMethod.Post, PricesPath, Fixture(PricesFixture));

        List<MarketplaceObservation> observations = await harness.FetchAllAsync(Context(harness, null, "A", "B", "C"));

        Assert.Equal([["A"], ["B"]], RequestedTitles());
        Assert.Equal(6, PricesOf(observations).Count);
        Assert.Equal(6, observations.Count);
        Assert.Equal(["1|2027-01-01T12:00:00.0000000Z", "2|2027-01-01T12:00:00.0000000Z"], observations.Select(observation => observation.NextResumeCursor).OfType<string>());
        Assert.StartsWith("2|", observations[^1].NextResumeCursor, StringComparison.Ordinal);
    }

    [Fact]
    public async Task APassResumesAfterTheCursorAndAFinishedPassWaitsForTheInterval()
    {
        ConnectorTestHarness<DMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Post, PricesPath, WriteTemporary("empty.json", """{"aggregatedPrices":[]}"""));

        await harness.FetchAllAsync(Context(harness, $"2|{TimeText(harness, -600)}", "A", "B", "C"));
        Assert.Equal([["C"]], RequestedTitles());

        Assert.Empty(await harness.FetchAllAsync(Context(harness, $"done|{TimeText(harness, -1799)}", "A")));
        Assert.Single(harness.Handler.ReceivedRequests);

        Assert.Single(await harness.FetchAllAsync(Context(harness, $"done|{TimeText(harness, -1800)}", "A")));
    }

    [Fact]
    public void SignatureMatchesKnownVector()
    {
        const string Body = """{"limit":"1"}""";

        string signature = DMarketRequestSigner.Sign("POST", PricesPath, Body, 1798804800, Seed);

        Assert.Equal("dmar ed25519 dc898b4ff5d31ed22bf8af9c4c05e48a18146aa39631875ac22fbd1045fff6a1fbedce9bff695dc0b84575672fe0df022b70f1a263b985ec9a671e070e909c04", signature);
        PublicKey publicKey = PublicKey.Import(SignatureAlgorithm.Ed25519, Convert.FromHexString(PublicKeyText), KeyBlobFormat.RawPublicKey);
        Assert.True(SignatureAlgorithm.Ed25519.Verify(
            publicKey,
            Encoding.UTF8.GetBytes("POST" + PricesPath + Body + "1798804800"),
            Convert.FromHexString(signature["dmar ed25519 ".Length..])));

        // DMarket's secret is the seed followed by the public key.
        Assert.Equal(signature, DMarketRequestSigner.Sign("POST", PricesPath, Body, 1798804800, Seed + PublicKeyText));
    }

    [Theory]
    [InlineData("wrong-secret-text")]
    [InlineData("0102")]
    public void AnUnusableSecretFailsWithoutBeingRepeated(string secret)
    {
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => DMarketRequestSigner.Sign("GET", "/", string.Empty, 1, secret));

        Assert.DoesNotContain(secret, exception.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task EveryRequestCarriesTheThreeHeadersWithTheCurrentTime()
    {
        ConnectorTestHarness<DMarketConnector> harness = CreateHarness(("Connectors:DMarket:BatchSize", "1"));
        harness.Handler.Map(HttpMethod.Post, PricesPath, Fixture(PricesFixture));

        await harness.FetchAllAsync(Context(harness, null, Redline, Asiimov));

        string now = harness.TimeProvider.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        Assert.Equal(2, harness.Handler.ReceivedRequests.Count);
        for (int index = 0; index < 2; index++)
        {
            HttpRequestMessage request = harness.Handler.ReceivedRequests[index];
            Assert.Equal(PublicKeyText, Assert.Single(request.Headers.GetValues("X-Api-Key")));
            Assert.Equal(now, Assert.Single(request.Headers.GetValues("X-Sign-Date")));
            Assert.Equal(
                DMarketRequestSigner.Sign("POST", PricesPath, receivedBodies[index], long.Parse(now, CultureInfo.InvariantCulture), Seed),
                Assert.Single(request.Headers.GetValues("X-Request-Sign")));
        }
    }

    [Theory]
    [InlineData("Connectors:DMarket:ApiKey")]
    [InlineData("Connectors:DMarket:ApiSecret")]
    public async Task MissingCredentialsSendNothing(string missingKey)
    {
        ConnectorTestHarness<DMarketConnector> harness = CreateHarness((missingKey, string.Empty));

        InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(() => harness.FetchAllAsync(Context(harness, null, Redline)));

        Assert.Equal("DMarket credentials are not configured", exception.Message);
        Assert.Empty(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task TooManyRequestsEndsTheRunAfterOneRequest()
    {
        ConnectorTestHarness<DMarketConnector> harness = CreateHarness();
        harness.Handler.MapStatus(HttpMethod.Post, PricesPath, HttpStatusCode.TooManyRequests);

        await Assert.ThrowsAsync<ConnectorPausedException>(() => harness.FetchAllAsync(Context(harness, null, Redline)));

        Assert.Single(harness.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task SecretNeverAppearsInLogs()
    {
        ConnectorTestHarness<DMarketConnector> harness = CreateHarness();
        harness.Handler.Map(HttpMethod.Post, PricesPath, Fixture(PricesFixture));

        await harness.FetchAllAsync(Context(harness, null, Redline));

        Assert.NotEmpty(logs.Messages);
        Assert.DoesNotContain(logs.Messages, message => message.Contains(Seed, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void FragmentIsSwitchedOffAndCompleteWithoutSecrets()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Configuration", $"Ingestion.{ConnectorName}.json");
        IConfiguration configuration = new ConfigurationBuilder().AddJsonFile(path, optional: false).Build();
        IConfigurationSection connector = configuration.GetSection($"Connectors:{ConnectorName}");

        Assert.False(connector.GetValue<bool>("Enabled"));
        Assert.True(connector.GetValue<bool>("DisplayEnabled"));
        Assert.True(connector.GetValue<bool>("RequiresReferencePrice"));
        Assert.Null(connector["ApiKey"]);
        Assert.Null(connector["ApiSecret"]);
        Assert.Equal((100, 100, 40000, 1800), (connector.GetValue<int>("PriceDivisor"), connector.GetValue<int>("BatchSize"), connector.GetValue<int>("MaximumItemsPerCycle"), connector.GetValue<int>("PollingIntervalSeconds")));
        Assert.All(["BaseAddress", "PriceBasis", "AttributionText", "TermsUrl", "GameIdentifier"], key => Assert.False(string.IsNullOrEmpty(connector[key]), key));

        // The affiliate template appends with "&", so both addresses it can follow need a query string.
        IConfigurationSection marketplace = configuration.GetSection($"Marketplaces:{ConnectorName}");
        Assert.Equal("{listingUrl}&ref=8QMeTuYrAY", marketplace["AffiliateUrlTemplate"]);
        Assert.Contains('?', connector["ListingUrlTemplate"]!);
        Assert.Contains('?', marketplace["WebsiteUrl"]!);
        Assert.Equal(240, configuration.GetValue<int>($"Jobs:ConnectorPollingJob:{ConnectorName}:IntervalSeconds"));
    }

    private ConnectorTestHarness<DMarketConnector> CreateHarness(params (string Key, string Value)[] overrides)
    {
        Dictionary<string, string?> settings = new()
        {
            ["Connectors:DMarket:ApiKey"] = PublicKeyText,
            ["Connectors:DMarket:ApiSecret"] = Seed,
        };
        foreach ((string key, string value) in overrides)
        {
            settings[key] = value;
        }

        ConnectorTestHarness<DMarketConnector> harness = ConnectorTestHarness.Create<DMarketConnector>(
            (services, configuration) =>
            {
                services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(logs));
                services.AddDMarketConnector(configuration);
                services.AddHttpClient(ConnectorName).AddHttpMessageHandler(() => new BodyRecordingHandler(receivedBodies));
            },
            settings);
        disposables.Add(harness);
        return harness;
    }

    /// <summary>The observations the polling job keeps: those with a name.</summary>
    private static List<MarketplaceObservation> PricesOf(List<MarketplaceObservation> observations) =>
        [.. observations.Where(observation => MarketplaceObservationValidator.IsValid(observation, out _))];

    private string[][] RequestedTitles() =>
        [.. receivedBodies.Select(body =>
        {
            using JsonDocument document = JsonDocument.Parse(body);
            return document.RootElement.GetProperty("filter").GetProperty("titles").EnumerateArray().Select(title => title.GetString()!).ToArray();
        })];

    private static ConnectorFetchContext Context(ConnectorTestHarness<DMarketConnector> harness, string? resumeCursor, params string[] marketHashNames) =>
        new("cs2", "730", harness.TimeProvider.GetUtcNow().UtcDateTime, marketHashNames, resumeCursor);

    private static string TimeText(ConnectorTestHarness<DMarketConnector> harness, int offsetSeconds) =>
        harness.TimeProvider.GetUtcNow().UtcDateTime.AddSeconds(offsetSeconds).ToString("O", CultureInfo.InvariantCulture);

    private static string Fixture(string fileName) => FixturePath.For(ConnectorName, fileName);

    private string WriteTemporary(string fileName, string content)
    {
        string path = Path.Combine(temporaryFolder, fileName);
        File.WriteAllText(path, content);
        return path;
    }

    /// <summary>Keeps the text of every body, because the client disposes a request after sending it.</summary>
    private sealed class BodyRecordingHandler(List<string> bodies) : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            bodies.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
            return await base.SendAsync(request, cancellationToken);
        }
    }

    private sealed class RecordingLoggerProvider : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<string> Messages { get; } = [];

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Messages.Enqueue(formatter(state, exception) + exception);

        public void Dispose()
        {
        }
    }
}
