using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Ingestion.History.Contract;
using VirtualEconomyIndex.Ingestion.History.SkinportSalesHistory;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.History.SkinportSalesHistory;

public sealed class SkinportSalesHistoryClientTests
{
    private const string SourceName = "SkinportSalesHistory";
    private const string HistoryPath = "/v1/sales/history";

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
    public async Task ExampleYieldsFourWindowsPerItemAndSendsBrotliHeader()
    {
        using TestContext context = TestContext.Create();
        context.Handler.Map(HttpMethod.Get, HistoryPath, FixtureFile("sales-history-documentation-example.json"));

        IReadOnlyList<SourceWindowStatistic> statistics = await context.Client.GetWindowStatisticsAsync("730", CancellationToken.None);

        HttpRequestMessage request = Assert.Single(context.Handler.ReceivedRequests);
        Assert.Equal("/v1/sales/history?app_id=730&currency=USD", request.RequestUri!.PathAndQuery);
        Assert.Contains(request.Headers.AcceptEncoding, value => value.Value == "br");

        SourceWindowStatistic[] ak = [.. statistics.Where(item => item.MarketHashName.StartsWith("AK-47", StringComparison.Ordinal))];
        Assert.Equal([1, 7, 30, 90], ak.Select(item => (int)item.WindowDays).ToArray());
    }

    [Fact]
    public async Task ZeroVolumeWindowsAreSkippedAndNullPricesKept()
    {
        using TestContext context = TestContext.Create();
        context.Handler.Map(HttpMethod.Get, HistoryPath, FixtureFile("sales-history-documentation-example.json"));

        IReadOnlyList<SourceWindowStatistic> statistics = await context.Client.GetWindowStatisticsAsync("730", CancellationToken.None);

        Assert.Equal([7, 30, 90], statistics.Where(item => item.MarketHashName.StartsWith('★')).Select(item => (int)item.WindowDays).ToArray());
        SourceWindowStatistic nullPrices = statistics.Single(item => item.MarketHashName.StartsWith("Glock", StringComparison.Ordinal) && item.WindowDays == 30);
        Assert.Equal(1380.0m, nullPrices.Minimum);
        Assert.Null(nullPrices.Average);
        Assert.Null(nullPrices.Median);
        Assert.DoesNotContain(statistics, item => item.MarketHashName == "Sticker | Never Sold");
    }

    [Fact]
    public async Task PriceUnitIsDollarsForAKnownItem()
    {
        using TestContext context = TestContext.Create();
        context.Handler.Map(HttpMethod.Get, HistoryPath, FixtureFile("sales-history-documentation-example.json"));

        IReadOnlyList<SourceWindowStatistic> statistics = await context.Client.GetWindowStatisticsAsync("730", CancellationToken.None);

        SourceWindowStatistic statistic = statistics.Single(item => item.MarketHashName.StartsWith("AK-47", StringComparison.Ordinal) && item.WindowDays == 30);
        Assert.Equal(new SourceWindowStatistic("AK-47 | Aquamarine Revenge (Battle-Scarred)", 30, 18.5m, 29.0m, 23.0m, 22.7m, 170, "USD"), statistic);
    }

    [Fact]
    public async Task MalformedRowIsSkippedNotThrown()
    {
        using TestContext context = TestContext.Create();
        context.Handler.Map(HttpMethod.Get, HistoryPath, FixtureFile("sales-history-documentation-example.json"));

        IReadOnlyList<SourceWindowStatistic> statistics = await context.Client.GetWindowStatisticsAsync("730", CancellationToken.None);

        Assert.DoesNotContain(statistics, item => item.MarketHashName == "Malformed | Volume");

        using MemoryStream stream = new("""[{"market_hash_name":"A","currency":"USD","last_7_days":{"volume":"x"}},{"currency":"USD"},5]"""u8.ToArray());
        SkinportSalesHistoryParseResult result = await SkinportSalesHistoryResponseParser.ParseAsync(stream, CancellationToken.None);
        Assert.Empty(result.Statistics);
        Assert.Equal(3, result.SkippedRowCount);
    }

    [Fact]
    public async Task EmptyResponseYieldsNothing()
    {
        string file = Path.Combine(Path.GetTempPath(), $"skinport-history-empty-{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(file, "[]");
        try
        {
            using TestContext context = TestContext.Create();
            context.Handler.Map(HttpMethod.Get, HistoryPath, file);

            Assert.Empty(await context.Client.GetWindowStatisticsAsync("730", CancellationToken.None));
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public async Task OtherCurrencyIsPassedThroughUnconverted()
    {
        using MemoryStream stream = new("""[{"market_hash_name":"A","currency":"EUR","last_7_days":{"min":1.5,"max":2.5,"avg":2.0,"median":2.0,"volume":3}}]"""u8.ToArray());

        SkinportSalesHistoryParseResult result = await SkinportSalesHistoryResponseParser.ParseAsync(stream, CancellationToken.None);

        SourceWindowStatistic statistic = Assert.Single(result.Statistics);
        Assert.Equal("EUR", statistic.CurrencyCode);
        Assert.Equal(1.5m, statistic.Minimum);
    }

    [Fact]
    public async Task DuplicateNameKeepsTheLargerVolumePerWindow()
    {
        using MemoryStream stream = new("""[{"market_hash_name":"A","currency":"USD","last_7_days":{"min":1,"max":2,"avg":1,"median":1,"volume":3}},{"market_hash_name":"A","currency":"USD","last_7_days":{"min":5,"max":6,"avg":5,"median":5,"volume":9}}]"""u8.ToArray());

        SkinportSalesHistoryParseResult result = await SkinportSalesHistoryResponseParser.ParseAsync(stream, CancellationToken.None);

        Assert.Equal(9, Assert.Single(result.Statistics).Volume);
    }

    [Fact]
    public async Task HttpTooManyRequestsSendsExactlyOneRequestAndPauses()
    {
        using TestContext context = TestContext.Create();
        context.Handler.MapStatus(HttpMethod.Get, HistoryPath, HttpStatusCode.TooManyRequests);

        await Assert.ThrowsAsync<ConnectorPausedException>(() => context.Client.GetWindowStatisticsAsync("730", CancellationToken.None));

        Assert.Single(context.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task PerItemSeriesIsNotSupported()
    {
        using TestContext context = TestContext.Create();

        Assert.False(context.Client.SupportsPerItemSeries);
        Assert.Equal(SourceName, context.Client.SourceName);
        await Assert.ThrowsAsync<NotSupportedException>(() => context.Client.GetDailySeriesAsync("cs2", "AK-47", CancellationToken.None));
    }

    [Fact]
    public void ClientIsRegisteredAsSourceHistoryClientAndFragmentIsComplete()
    {
        using TestContext context = TestContext.Create();
        Assert.Same(context.Client, context.Provider.GetServices<ISourceHistoryClient>().Single());

        string fragmentPath = Path.Combine(AppContext.BaseDirectory, "Configuration", "Ingestion.SkinportSalesHistory.json");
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
        Assert.Equal("Sales statistics from Skinport", connector.GetProperty("AttributionText").GetString());
        Assert.Equal(300, connector.GetProperty("RateLimit").GetProperty("PeriodSeconds").GetInt32());
        Assert.Equal(1, connector.GetProperty("RateLimit").GetProperty("TokensPerPeriod").GetInt32());
        Assert.Equal("https://api.skinport.com/", connector.GetProperty("BaseAddress").GetString());
        Assert.NotNull(context.Provider.GetRequiredService<IOptionsMonitor<ConnectorOptions>>().Get(SourceName));
    }

    private sealed class TestContext : IDisposable
    {
        private TestContext(ServiceProvider provider, RecordedResponseHandler handler)
        {
            Provider = provider;
            Handler = handler;
            Client = provider.GetRequiredService<SkinportSalesHistoryClient>();
        }

        public ServiceProvider Provider { get; }

        public RecordedResponseHandler Handler { get; }

        public SkinportSalesHistoryClient Client { get; }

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
            services.AddSkinportSalesHistoryClient(configuration);
            services.AddHttpClient(SourceName).ConfigurePrimaryHttpMessageHandler(() => handler);
            ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
            return new TestContext(provider, handler);
        }

        public void Dispose() => Provider.Dispose();
    }
}
