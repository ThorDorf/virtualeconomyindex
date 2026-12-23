using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Ingestion.History.Contract;
using VirtualEconomyIndex.Ingestion.History.CsFloatHistory;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.History.CsFloatHistory;

public sealed class CsFloatHistoryClientTests
{
    private const string SourceName = "CsFloatHistory";
    private const string HistoryPrefix = "/api/v1/history/";
    private const string RedlineFieldTested = "AK-47 | Redline (Field-Tested)";

    private static readonly string[] ConfigurationKeys =
    [
        "Enabled", "DisplayEnabled", "BaseAddress", "PollingIntervalSeconds", "RateLimit:TokenLimit",
        "RateLimit:TokensPerPeriod", "RateLimit:PeriodSeconds", "MaximumItemsPerCycle", "IncludeInReferencePrice",
        "PriceBasis", "AttributionText", "TermsUrl", "TermsReviewedOnDate",
    ];

    // The test project copies fixtures only from Connectors/, Catalogue/ and similar folders and its project file is not
    // owned by this task, so the fixture is read from the source folder next to this file.
    private static string FixtureFile(string name, [System.Runtime.CompilerServices.CallerFilePath] string sourceFilePath = "") =>
        Path.Combine(Path.GetDirectoryName(sourceFilePath)!, "Fixtures", name);

    [Fact]
    public async Task RequestPathIsTheEscapedItemGraphWithoutCredentials()
    {
        using TestContext context = TestContext.Create();
        context.Handler.Map(HttpMethod.Get, HistoryPrefix, FixtureFile("graph-documentation-example.json"));

        await context.Client.GetDailySeriesAsync("cs2", RedlineFieldTested, CancellationToken.None);

        HttpRequestMessage request = Assert.Single(context.Handler.ReceivedRequests);
        Assert.Equal("/api/v1/history/AK-47%20%7C%20Redline%20%28Field-Tested%29/graph", request.RequestUri!.PathAndQuery);
        Assert.False(request.Headers.Contains("Cookie"));
        Assert.False(request.Headers.Contains("Authorization"));
    }

    [Fact]
    public async Task PricesAreReadInDollarsNotCents()
    {
        using TestContext context = TestContext.Create();
        context.Handler.Map(HttpMethod.Get, HistoryPrefix, FixtureFile("graph-documentation-example.json"));

        IReadOnlyList<SourceDailyPoint> points = await context.Client.GetDailySeriesAsync("cs2", RedlineFieldTested, CancellationToken.None);

        SourceDailyPoint first = points[0];
        Assert.Equal(new DateOnly(2026, 12, 20), first.Date);
        Assert.Equal("AverageSale", first.PriceKind);
        Assert.Equal(57.21717391304348m, first.Price);
        Assert.Equal("USD", first.CurrencyCode);
        Assert.Equal(46, first.Volume);
    }

    [Fact]
    public async Task MalformedDuplicateAndUnpricedRowsAreSkippedAndCounted()
    {
        using MemoryStream stream = new("""
            [{"count":1,"day":"2026-12-20T00:00:00Z","avg_price":5000},
             {"count":1,"day":"2026-12-20T00:00:00Z","avg_price":6000},
             {"count":0,"day":"2026-12-19T00:00:00Z","avg_price":null},
             {"count":1,"day":"not-a-date","avg_price":5000},
             {"count":1,"day":"2026-12-18T00:00:00Z","avg_price":-5},
             "text",
             {"count":"x","day":"2026-12-17T00:00:00Z","avg_price":4500}]
            """u8.ToArray());

        CsFloatHistoryParseResult result = await CsFloatHistoryResponseParser.ParseAsync(stream, CancellationToken.None);

        SourceDailyPoint point = Assert.Single(result.Points);
        Assert.Equal(50m, point.Price);
        Assert.Equal(6, result.SkippedRowCount);
    }

    [Fact]
    public async Task FixtureYieldsThreePointsAndSkipsFive()
    {
        using MemoryStream stream = new(await File.ReadAllBytesAsync(FixtureFile("graph-documentation-example.json")));

        CsFloatHistoryParseResult result = await CsFloatHistoryResponseParser.ParseAsync(stream, CancellationToken.None);

        Assert.Equal(new[] { new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 19), new DateOnly(2026, 12, 16) }, result.Points.Select(point => point.Date).ToArray());
        Assert.Equal(5, result.SkippedRowCount);
    }

    [Fact]
    public async Task EmptyArrayYieldsNothing()
    {
        using MemoryStream stream = new("[]"u8.ToArray());

        CsFloatHistoryParseResult result = await CsFloatHistoryResponseParser.ParseAsync(stream, CancellationToken.None);

        Assert.Empty(result.Points);
        Assert.Equal(0, result.SkippedRowCount);
    }

    [Fact]
    public async Task HttpTooManyRequestsSendsExactlyOneRequestAndPauses()
    {
        using TestContext context = TestContext.Create();
        context.Handler.MapStatus(HttpMethod.Get, HistoryPrefix, HttpStatusCode.TooManyRequests);

        await Assert.ThrowsAsync<ConnectorPausedException>(() => context.Client.GetDailySeriesAsync("cs2", RedlineFieldTested, CancellationToken.None));

        Assert.Single(context.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task WindowStatisticsAreNotPublishedAndPerItemSeriesIsSupported()
    {
        using TestContext context = TestContext.Create();

        Assert.True(context.Client.SupportsPerItemSeries);
        Assert.Equal(SourceName, context.Client.SourceName);
        Assert.Empty(await context.Client.GetWindowStatisticsAsync("cs2", CancellationToken.None));
        Assert.Empty(context.Handler.ReceivedRequests);
    }

    [Fact]
    public void ClientIsRegisteredAsSourceHistoryClientAndFragmentIsComplete()
    {
        using TestContext context = TestContext.Create();
        Assert.Same(context.Client, context.Provider.GetServices<ISourceHistoryClient>().Single());

        string fragmentPath = Path.Combine(AppContext.BaseDirectory, "Configuration", "Ingestion.CsFloatHistory.json");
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
        Assert.Equal("CSFloat sale history", connector.GetProperty("AttributionText").GetString());
        Assert.Equal(175, connector.GetProperty("RateLimit").GetProperty("PeriodSeconds").GetInt32());
        Assert.Equal(1, connector.GetProperty("RateLimit").GetProperty("TokensPerPeriod").GetInt32());
        Assert.Equal("https://csfloat.com/", connector.GetProperty("BaseAddress").GetString());
        Assert.NotNull(context.Provider.GetRequiredService<IOptionsMonitor<ConnectorOptions>>().Get(SourceName));
    }

    private sealed class TestContext : IDisposable
    {
        private TestContext(ServiceProvider provider, RecordedResponseHandler handler)
        {
            Provider = provider;
            Handler = handler;
            Client = provider.GetRequiredService<CsFloatHistoryClient>();
        }

        public ServiceProvider Provider { get; }

        public RecordedResponseHandler Handler { get; }

        public CsFloatHistoryClient Client { get; }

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
            services.AddCsFloatHistoryClient(configuration);
            services.AddHttpClient(SourceName).ConfigurePrimaryHttpMessageHandler(() => handler);
            ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
            return new TestContext(provider, handler);
        }

        public void Dispose() => Provider.Dispose();
    }
}
