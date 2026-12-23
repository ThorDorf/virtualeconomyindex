using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Ingestion.History.Contract;
using VirtualEconomyIndex.Ingestion.History.SteamListingHistory;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.History.SteamListingHistory;

public sealed class SteamListingHistoryClientTests
{
    private const string SourceName = "SteamListingHistory";
    private const string ItemName = "AK-47 | Redline (Field-Tested)";
    private const string ListingPath = "/market/listings/730/AK-47%20%7C%20Redline%20%28Field-Tested%29";

    /// <summary>A live answer of 22 December 2026, cut to five queries and a few days each.</summary>
    private const string LivePage = "listing-page-2026-12-22.html";

    private static readonly string[] ConfigurationKeys =
    [
        "Enabled", "DisplayEnabled", "BaseAddress", "PollingIntervalSeconds", "RateLimit:TokenLimit",
        "RateLimit:TokensPerPeriod", "RateLimit:PeriodSeconds", "MaximumItemsPerCycle", "IncludeInReferencePrice",
        "PriceBasis", "AttributionText", "TermsUrl", "TermsReviewedOnDate", "Backoff:InitialPauseSeconds",
    ];

    // The test project copies fixtures only from Connectors/, Catalogue/ and similar folders and its project file is not
    // owned by this task, so fixtures are read from the source folder next to this file.
    private static string FixtureFile(string name, [System.Runtime.CompilerServices.CallerFilePath] string sourceFilePath = "") =>
        Path.Combine(Path.GetDirectoryName(sourceFilePath)!, "Fixtures", name);

    [Fact]
    public async Task ARealPageGivesTheSeriesOfTheRequestedItemAndNotOfTheFirstOneOnThePage()
    {
        using TestContext context = TestContext.Create();
        context.Handler.Map(HttpMethod.Get, ListingPath, FixtureFile(LivePage));

        IReadOnlyList<SourceDailyPoint> points = await context.Client.GetDailySeriesAsync("730", ItemName, CancellationToken.None);

        HttpRequestMessage request = Assert.Single(context.Handler.ReceivedRequests);
        Assert.Equal(ListingPath, request.RequestUri!.AbsolutePath);

        // The Battle-Scarred history, 25.98 dollars on the first day, stands before this one. The December days are made of hourly points.
        Assert.Equal(
            [(new DateOnly(2026, 11, 10), 33.15m, 67), (new DateOnly(2026, 11, 11), 32.49m, 60), (new DateOnly(2026, 11, 12), 35.24m, 58), (new DateOnly(2026, 12, 19), 28.03m, 70), (new DateOnly(2026, 12, 20), 27.21m, 90), (new DateOnly(2026, 12, 21), 29.90m, 35)],
            points.Select(point => (point.Date, Math.Round(point.Price, 2), point.Volume!.Value)));
        Assert.All(points, point => Assert.Equal(("MedianSale", "USD"), (point.PriceKind, point.CurrencyCode)));
    }

    [Fact]
    public async Task OnePageGivesTheSeriesOfEveryVersionOfTheItem()
    {
        using TestContext context = TestContext.Create();
        context.Handler.Map(HttpMethod.Get, ListingPath, FixtureFile(LivePage));

        IReadOnlyDictionary<string, IReadOnlyList<SourceDailyPoint>> series =
            await context.Client.GetDailySeriesWithRelatedAsync("730", ItemName, CancellationToken.None);

        Assert.Equal(
            ["AK-47 | Redline (Battle-Scarred)", ItemName, "Souvenir AK-47 | Redline (Minimal Wear)", "StatTrak™ AK-47 | Redline (Field-Tested)"],
            series.Keys);
        Assert.Empty(series["Souvenir AK-47 | Redline (Minimal Wear)"]);
        Assert.NotEmpty(series["StatTrak™ AK-47 | Redline (Field-Tested)"]);
    }

    [Fact]
    public void WeightedMedianIsNotThePlainMedianOrTheMean()
    {
        IReadOnlyList<SourceDailyPoint> points = SteamListingHistoryPageParser.Aggregate(
            [
                new SteamListingHistoryPoint(1_800_000_000, 1m, 1),
                new SteamListingHistoryPoint(1_800_000_060, 2m, 1),
                new SteamListingHistoryPoint(1_800_000_120, 100m, 8),
            ],
            "USD");

        Assert.Equal(100m, Assert.Single(points).Price);
        Assert.Equal(10, points[0].Volume);
    }

    [Fact]
    public void DayWithNoPurchasesUsesThePlainMedian()
    {
        IReadOnlyList<SourceDailyPoint> points = SteamListingHistoryPageParser.Aggregate(
            [
                new SteamListingHistoryPoint(1_800_000_000, 1m, 0),
                new SteamListingHistoryPoint(1_800_000_060, 2m, 0),
                new SteamListingHistoryPoint(1_800_000_120, 3m, 0),
            ],
            "USD");

        Assert.Equal(2m, Assert.Single(points).Price);
        Assert.Equal(0, points[0].Volume);
    }

    [Fact]
    public void MalformedPointIsSkippedAndCounted()
    {
        SteamListingHistoryParseResult result = ParseQueries(
            PriceHistory("Alpha", 3, """{"time":"bad","price_median":1,"purchases":1},{"time":1790812800,"price_median":"2.5","purchases":"3"}"""));

        Assert.Equal(1, result.SkippedPointCount);
        Assert.Equal(new SourceDailyPoint(new DateOnly(2026, 10, 1), "MedianSale", 2.5m, "EUR", 3), Assert.Single(result.SeriesByName["Alpha"]));
    }

    [Fact]
    public async Task AnItemThePageHasNoHistoryOfReturnsAnEmptyList()
    {
        using TestContext context = TestContext.Create();
        context.Handler.Map(HttpMethod.Get, "/market/listings/730/Unknown", FixtureFile(LivePage));

        Assert.Empty(await context.Client.GetDailySeriesAsync("730", "Unknown", CancellationToken.None));
    }

    [Theory]
    [InlineData("<html><body>Something else</body></html>")]
    [InlineData("""<script>{"queryData":null}</script>""")]
    [InlineData("""<script>{"queryData":"{\"mutations\":[]}"}</script>""")]
    public void APageOfAnotherShapeIsAnErrorAndNotAnEmptyHistory(string page)
    {
        Assert.Throws<InvalidDataException>(() => SteamListingHistoryPageParser.Parse(Encoding.UTF8.GetBytes(page)));
    }

    [Theory]
    [InlineData(1, "USD")]
    [InlineData(3, "EUR")]
    [InlineData(2, "GBP")]
    public void CurrencyIdentifierIsMapped(int identifier, string expectedCode)
    {
        SteamListingHistoryParseResult result = ParseQueries(PriceHistory("Alpha", identifier, """{"time":1790812800,"price_median":1,"purchases":1}"""));

        Assert.Equal(expectedCode, Assert.Single(result.SeriesByName["Alpha"]).CurrencyCode);
    }

    [Fact]
    public void UnknownCurrencyYieldsNoSeries()
    {
        Assert.Empty(ParseQueries(PriceHistory("Alpha", 999, """{"time":1790812800,"price_median":1,"purchases":1}""")).SeriesByName);
    }

    [Fact]
    public async Task HttpTooManyRequestsSendsExactlyOneRequestAndPauses()
    {
        using TestContext context = TestContext.Create();
        context.Handler.MapStatus(HttpMethod.Get, ListingPath, HttpStatusCode.TooManyRequests);

        await Assert.ThrowsAsync<ConnectorPausedException>(() => context.Client.GetDailySeriesAsync("730", ItemName, CancellationToken.None));

        Assert.Single(context.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task NoCookieIsEverSent()
    {
        using TestContext context = TestContext.Create();
        context.Handler.Map(HttpMethod.Get, ListingPath, FixtureFile(LivePage));

        await context.Client.GetDailySeriesAsync("730", ItemName, CancellationToken.None);

        HttpRequestMessage request = Assert.Single(context.Handler.ReceivedRequests);
        Assert.False(request.Headers.Contains("Cookie"));

        using SocketsHttpHandler handler = SteamListingHistoryClient.CreatePrimaryHandler();
        Assert.False(handler.UseCookies);
        Assert.Equal(DecompressionMethods.All, handler.AutomaticDecompression);
    }

    [Fact]
    public async Task WindowStatisticsAreEmptyAndSourceIsDescribed()
    {
        using TestContext context = TestContext.Create();

        Assert.True(context.Client.SupportsPerItemSeries);
        Assert.Equal(SourceName, context.Client.SourceName);
        Assert.Empty(await context.Client.GetWindowStatisticsAsync("730", CancellationToken.None));
        Assert.Empty(context.Handler.ReceivedRequests);
    }

    [Fact]
    public void ClientIsRegisteredAsSourceHistoryClientAndFragmentIsComplete()
    {
        using TestContext context = TestContext.Create();
        Assert.Same(context.Client, context.Provider.GetServices<ISourceHistoryClient>().Single());

        string fragmentPath = Path.Combine(AppContext.BaseDirectory, "Configuration", "Ingestion.SteamListingHistory.json");
        Assert.True(File.Exists(fragmentPath), $"The fragment is not in the output folder: {fragmentPath}");
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(fragmentPath));
        JsonElement connector = document.RootElement.GetProperty("Connectors").GetProperty(SourceName);
        foreach (string key in ConfigurationKeys)
        {
            JsonElement current = connector;
            foreach (string part in key.Split(':'))
            {
                Assert.True(current.TryGetProperty(part, out current), $"Missing key Connectors:{SourceName}:{key}");
            }
        }

        Assert.True(connector.GetProperty("Enabled").GetBoolean());
        Assert.Equal("https://steamcommunity.com/", connector.GetProperty("BaseAddress").GetString());
        Assert.Equal(12, connector.GetProperty("RateLimit").GetProperty("PeriodSeconds").GetInt32());
        Assert.Equal(1, connector.GetProperty("RateLimit").GetProperty("TokensPerPeriod").GetInt32());
        Assert.Equal(600, connector.GetProperty("Backoff").GetProperty("InitialPauseSeconds").GetInt32());
        Assert.Equal(
            "Steam Community Market median sale prices. Not affiliated with Valve Corporation.",
            connector.GetProperty("AttributionText").GetString());
        Assert.NotNull(context.Provider.GetRequiredService<IOptionsMonitor<ConnectorOptions>>().Get(SourceName));
    }

    [Fact]
    public void ThePageNamesTheHeroAndEveryPartOfTheSet()
    {
        const string Lines = """
            {"value":"Used By: Sand King"},{"value":" "},{"value":"Styles:","color":"9da1a9"},{"value":" Raider&#39;s Shoulder","color":"9da1a9"},{"value":" Cold Rage","color":"6c7075"},
            {"value":" "},{"value":"Tunnel Raider","color":"9da1a9"},{"value":"Tunnel Raider Arms","color":"6c7075"},{"value":"Raider&#39;s Shoulder","color":"6c7075"},{"value":"A long story."}
            """;

        SourceItemOutfit outfit = ParseQueries(Description("Raider's Shoulder", Lines)).OutfitsByName["Raider's Shoulder"];

        Assert.Equal(("Sand King", "Tunnel Raider"), (outfit.Hero, outfit.SetName));
        Assert.Equal(["Tunnel Raider Arms", "Raider's Shoulder"], outfit.SetParts);
    }

    [Theory]
    [InlineData("""{"value":"Manifold Paradox","color":"9da1a9"},{"value":"Manifold Paradox","color":"6c7075"}""")]
    [InlineData("""{"value":"Other set","color":"9da1a9"},{"value":"Part one","color":"6c7075"},{"value":"Part two","color":"6c7075"}""")]
    [InlineData("")]
    public void AnItemOutsideASetHasOnlyItsHero(string lines)
    {
        SourceItemOutfit outfit = ParseQueries(Description("Manifold Paradox", lines)).OutfitsByName["Manifold Paradox"];

        Assert.Equal(("Sand King", null), (outfit.Hero, outfit.SetName));
        Assert.Empty(outfit.SetParts);
    }

    private static string Description(string name, string lines) =>
        $$$"""{"state":{"data":{"descriptions":[{{{lines}}}],"tags":[{"category":"Slot","localized_tag_name":"Back"},{"category":"Hero","localized_tag_name":"Sand King"}]}},"queryKey":["market","description",570,"{{{name}}}"]}""";

    private static string PriceHistory(string name, int currencyIdentifier, string points) =>
        $$$"""{"state":{"data":{"ecurrency":{{{currencyIdentifier}}},"prices":[{{{points}}}]}},"queryKey":["market","pricehistory",730,"{{{name}}}"]}""";

    private static SteamListingHistoryParseResult ParseQueries(string query)
    {
        string queryData = $$"""{"mutations":[],"queries":[{{query}}]}""";
        return SteamListingHistoryPageParser.Parse(Encoding.UTF8.GetBytes($$$"""<script>window.SSR={"queryData":{{{JsonSerializer.Serialize(queryData)}}}};</script>"""));
    }

    private sealed class TestContext : IDisposable
    {
        private TestContext(ServiceProvider provider, RecordedResponseHandler handler)
        {
            Provider = provider;
            Handler = handler;
            Client = provider.GetRequiredService<SteamListingHistoryClient>();
        }

        public ServiceProvider Provider { get; }

        public RecordedResponseHandler Handler { get; }

        public SteamListingHistoryClient Client { get; }

        public static TestContext Create()
        {
            string folder = Path.Combine(AppContext.BaseDirectory, "Configuration");
            IConfiguration configuration = new ConfigurationBuilder()
                .AddJsonFile(Path.Combine(folder, "Ingestion.Shared.json"), optional: false)
                .AddJsonFile(Path.Combine(folder, $"Ingestion.{SourceName}.json"), optional: false)
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    [$"Connectors:{SourceName}:RateLimit:TokenLimit"] = "1000",
                    [$"Connectors:{SourceName}:RateLimit:TokensPerPeriod"] = "1000",
                    [$"Connectors:{SourceName}:RateLimit:PeriodSeconds"] = "1",
                })
                .Build();

            RecordedResponseHandler handler = new();
            ServiceCollection services = new();
            services.AddLogging();
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero)));
            services.AddSteamListingHistoryClient(configuration);
            services.AddHttpClient(SourceName).ConfigurePrimaryHttpMessageHandler(() => handler);
            ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
            return new TestContext(provider, handler);
        }

        public void Dispose() => Provider.Dispose();
    }
}
