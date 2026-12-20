using System.Net;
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
    public async Task FixtureGivesOnePointPerDayInDayOrder()
    {
        using TestContext context = TestContext.Create();
        context.Handler.Map(HttpMethod.Get, ListingPath, FixtureFile("listing-page-hand-built.html"));

        IReadOnlyList<SourceDailyPoint> points = await context.Client.GetDailySeriesAsync("730", ItemName, CancellationToken.None);

        HttpRequestMessage request = Assert.Single(context.Handler.ReceivedRequests);
        Assert.Equal(ListingPath, request.RequestUri!.AbsolutePath);
        Assert.Equal(
            [new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 2), new DateOnly(2026, 10, 3), new DateOnly(2026, 12, 15), new DateOnly(2026, 12, 16)],
            points.Select(point => point.Date).ToArray());
        Assert.All(points, point => Assert.Equal("MedianSale", point.PriceKind));
        Assert.All(points, point => Assert.Equal("EUR", point.CurrencyCode));
        Assert.Equal(new SourceDailyPoint(new DateOnly(2026, 10, 1), "MedianSale", 10.5m, "EUR", 20), points[0]);
    }

    [Fact]
    public async Task HourlyPointsOfOneDayAreAggregated()
    {
        using TestContext context = TestContext.Create();
        context.Handler.Map(HttpMethod.Get, ListingPath, FixtureFile("listing-page-hand-built.html"));

        IReadOnlyList<SourceDailyPoint> points = await context.Client.GetDailySeriesAsync("730", ItemName, CancellationToken.None);

        // Prices 9 (1 purchase), 13 (2), 14 (10), 20 (1): half of 14 purchases is reached at 14.
        SourceDailyPoint day = points.Single(point => point.Date == new DateOnly(2026, 12, 15));
        Assert.Equal(14.0m, day.Price);
        Assert.Equal(14, day.Volume);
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
        SteamListingHistoryParseResult result = SteamListingHistoryPageParser.Parse(File.ReadAllText(FixtureFile("listing-page-hand-built.html")));

        Assert.Equal(1, result.SkippedPointCount);
        Assert.Equal("EUR", result.CurrencyCode);
    }

    [Fact]
    public async Task PageWithoutPricesArrayReturnsAnEmptyList()
    {
        using TestContext context = TestContext.Create();
        context.Handler.Map(HttpMethod.Get, ListingPath, FixtureFile("listing-page-no-prices-array.html"));

        Assert.Empty(await context.Client.GetDailySeriesAsync("730", ItemName, CancellationToken.None));
    }

    [Fact]
    public async Task ItemWithNoSalesReturnsAnEmptyList()
    {
        using TestContext context = TestContext.Create();
        context.Handler.Map(HttpMethod.Get, ListingPath, FixtureFile("listing-page-no-sales.html"));

        Assert.Empty(await context.Client.GetDailySeriesAsync("730", ItemName, CancellationToken.None));
    }

    [Fact]
    public void HtmlEscapedStateIsRead()
    {
        string page = """<div data-state="{&quot;eCurrency&quot;:1,&quot;prices&quot;:[{&quot;time&quot;:1790812800,&quot;price_median&quot;:2.5,&quot;purchases&quot;:3}]}"></div>""";

        SteamListingHistoryParseResult result = SteamListingHistoryPageParser.Parse(page);

        Assert.Equal(new SourceDailyPoint(new DateOnly(2026, 10, 1), "MedianSale", 2.5m, "USD", 3), Assert.Single(result.Points));
    }

    [Theory]
    [InlineData(1, "USD")]
    [InlineData(3, "EUR")]
    [InlineData(2, "GBP")]
    public void CurrencyIdentifierIsMapped(int identifier, string expectedCode)
    {
        string page = $$"""{"eCurrency":{{identifier}},"prices":[{"time":1790812800,"price_median":1,"purchases":1}]}""";

        Assert.Equal(expectedCode, SteamListingHistoryPageParser.Parse(page).CurrencyCode);
    }

    [Fact]
    public void UnknownCurrencyYieldsNoPoints()
    {
        string page = """{"eCurrency":999,"prices":[{"time":1790812800,"price_median":1,"purchases":1}]}""";

        Assert.Empty(SteamListingHistoryPageParser.Parse(page).Points);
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
        context.Handler.Map(HttpMethod.Get, ListingPath, FixtureFile("listing-page-hand-built.html"));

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
