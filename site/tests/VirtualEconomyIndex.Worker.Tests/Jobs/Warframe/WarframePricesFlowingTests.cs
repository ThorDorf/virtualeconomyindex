using System.Globalization;
using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Ingestion.Connectors.WarframeMarket;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;
using VirtualEconomyIndex.Worker.Jobs.Warframe;
using VirtualEconomyIndex.Worker.Jobs.MarketplaceConfigurationSyncJob;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.Warframe;

/// <summary>
/// Warframe from the item list to the reference price, the history and the parts of a set, through the real connector and
/// the shipped configuration, with hand-written responses. The prices must arrive in platinum, unconverted (URL-3).
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class WarframePricesFlowingTests(DatabaseFixture fixture) : IAsyncLifetime, IDisposable
{
    private const string OfGame = " JOIN item_variants AS variant ON variant.identifier = facts.variant_identifier JOIN games AS game ON game.identifier = variant.game_identifier AND game.slug = 'warframe' ";

    private static readonly DateTime NowUtc = DatabaseFixture.SampleNowUtc;

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(NowUtc));
    private readonly string folder = Directory.CreateTempSubdirectory("warframe-").FullName;
    private readonly RecordedResponseHandler handler = new();

    public void Dispose() => handler.Dispose();

    public Task InitializeAsync() => fixture.ResetAsync();

    public async Task DisposeAsync()
    {
        Directory.Delete(folder, recursive: true);
        await fixture.ResetAsync();
    }

    [Fact]
    public async Task CataloguePartsPricesAndHistoryArriveInPlatinum()
    {
        var today = DateOnly.FromDateTime(NowUtc);
        Answer("/v2/items", """
            {"data":[
             {"slug":"akjagara_prime_set","tags":["weapon","prime","set"],"i18n":{"en":{"name":"Akjagara Prime Set"}}},
             {"slug":"ayatan_piv_sculpture","tags":["ayatan_sculpture"],"maxCyanStars":2,"i18n":{"en":{"name":"Ayatan Piv Sculpture"}}},
             {"slug":"akjagara_prime_barrel","tags":["component","weapon","prime"],"i18n":{"en":{"name":"Akjagara Prime Barrel"}}},
             {"slug":"arcane_energize","tags":["arcane_enhancement","legendary"],"maxRank":5,"i18n":{"en":{"name":"Arcane Energize"}}},
             {"slug":"never_traded","tags":[],"i18n":{"en":{"name":"Never Traded"}}}]}
            """);
        Answer("/v2/item/akjagara_prime_set/set", """
            {"data":{"items":[{"slug":"akjagara_prime_set","setRoot":true},{"slug":"akjagara_prime_barrel","setRoot":false,"quantityInSet":2}]}}
            """);
        Orders("akjagara_prime_barrel/top", 15, 10);
        Orders("akjagara_prime_set/top", 25, 20);
        Orders("arcane_energize/top?rank=0", 8, 4);
        Orders("arcane_energize/top?rank=5", 120, 82);

        // The newest day is not published yet, and one day of the past never was.
        Trades(today.AddDays(-2), 118);
        Trades(today.AddDays(-4), 110);
        handler.MapStatus(HttpMethod.Get, DayPath(today.AddDays(-1)), HttpStatusCode.NotFound);
        handler.MapStatus(HttpMethod.Get, DayPath(today.AddDays(-3)), HttpStatusCode.NotFound);
        await using var provider = CreateProvider();

        await RunAsync(provider, "MarketplaceConfigurationSyncJob");
        Assert.Contains("3 added", (await RunAsync(provider, "WarframeCatalogueImportJob")).Summary, StringComparison.Ordinal);
        Assert.Contains("1 sets", (await RunAsync(provider, "WarframeSetPartsImportJob")).Summary, StringComparison.Ordinal);
        Assert.Contains("0 sets", (await RunAsync(provider, "WarframeSetPartsImportJob")).Summary, StringComparison.Ordinal);

        var poll = await RunAsync(provider, JobScheduleReader.ConnectorPollingJobNamePrefix + "WarframeMarket");
        Assert.Contains("matched=4 unmatched=0 invalid=0 changed=4 rejected=0 unconvertible=0", poll.Summary, StringComparison.Ordinal);
        await RunAsync(provider, "ReferencePriceJob");
        Assert.Equal(168m, await ReadAsync("SELECT SUM(facts.price) FROM reference_prices AS facts" + OfGame));

        Assert.Contains("8 daily prices stored, 2 days not published", (await RunAsync(provider, "WarframeHistoryImportJob")).Summary, StringComparison.Ordinal);
        Assert.Equal(118m, await ReadAsync("SELECT MAX(facts.price_amount) FROM source_price_daily AS facts" + OfGame + "WHERE facts.source_name = 'RelicsRun' AND facts.currency_code = 'XXX'"));

        // The next run asks only for the day after the newest stored one.
        Assert.Contains("0 daily prices stored, 1 days not published", (await RunAsync(provider, "WarframeHistoryImportJob")).Summary, StringComparison.Ordinal);

        // A part leads to its set, and the set to its parts with their quantity.
        await using var scope = provider.CreateAsyncScope();
        var query = scope.ServiceProvider.GetRequiredService<IWarframeSetQuery>();
        foreach (var key in new[] { "akjagara_prime_barrel", "akjagara_prime_set" })
        {
            var set = await query.GetAsync((int)await ReadAsync($"SELECT identifier FROM items WHERE source_key = '{key}'"), 35, CancellationToken.None);
            Assert.Equal(25m, set!.Set.Price);
            Assert.Equal((2, 15m), (set.Parts.Single().Quantity, set.Parts.Single().Price));
        }

        Assert.Null(await query.GetAsync((int)await ReadAsync("SELECT identifier FROM items WHERE source_key = 'arcane_energize'"), 35, CancellationToken.None));
    }

    [Fact]
    public async Task NewItemsJoinOnlyWhileThereIsRoomAndGetTheWholeHistory()
    {
        var today = DateOnly.FromDateTime(NowUtc);
        const string Arcane = """{"slug":"arcane_energize","tags":["arcane_enhancement"],"maxRank":5,"i18n":{"en":{"name":"Arcane Energize"}}}""";
        const string SetAndPart = """
            {"slug":"akjagara_prime_set","tags":["prime","set"],"i18n":{"en":{"name":"Akjagara Prime Set"}}},
            {"slug":"akjagara_prime_link","tags":["prime"],"i18n":{"en":{"name":"Akjagara Prime Link"}}},
            {"slug":"akjagara_other","tags":[],"i18n":{"en":{"name":"Akjagara Prime Barrel"}}}
            """;
        Answer("/v2/items", "{\"data\":[" + Arcane + "]}");
        Trades(today.AddDays(-1), 118);
        Trades(today.AddDays(-2), 118);
        Trades(today.AddDays(-3), 118);
        Answer(DayPath(today.AddDays(-4)), "<html>broken</html>");
        await using var provider = CreateProvider(("Warframe:MinimumItems", "1"), ("Warframe:MaximumItems", "3"));

        await RunAsync(provider, "MarketplaceConfigurationSyncJob");
        await RunAsync(provider, "WarframeCatalogueImportJob");
        Assert.Contains("6 daily prices stored, 1 days", (await RunAsync(provider, "WarframeHistoryImportJob")).Summary, StringComparison.Ordinal);

        // The set brings its part, which nobody traded, and then the catalogue is full.
        clock.Advance(TimeSpan.FromHours(1));
        Answer("/v2/items", "{\"data\":[" + Arcane + "," + SetAndPart + "]}");
        await RunAsync(provider, "WarframeCatalogueImportJob");
        Assert.Equal(3m, await ReadAsync("SELECT COUNT(*) FROM items WHERE source_key IN ('arcane_energize', 'akjagara_prime_set', 'akjagara_prime_link')"));
        Assert.Equal(0m, await ReadAsync("SELECT COUNT(*) FROM items WHERE source_key = 'akjagara_other'"));
        Assert.Contains("9 daily prices stored, 1 days", (await RunAsync(provider, "WarframeHistoryImportJob")).Summary, StringComparison.Ordinal);
        Assert.Contains("0 daily prices stored, 0 days", (await RunAsync(provider, "WarframeHistoryImportJob")).Summary, StringComparison.Ordinal);

        // An answer without parts is not kept, so the next run asks again.
        Answer("/v2/item/akjagara_prime_set/set", """{"data":{"items":[{"slug":"akjagara_prime_set","setRoot":true}]}}""");
        Assert.Contains("0 sets with their parts stored, 1 without", (await RunAsync(provider, "WarframeSetPartsImportJob")).Summary, StringComparison.Ordinal);
        Answer("/v2/item/akjagara_prime_set/set", """{"data":{"items":[{"slug":"akjagara_prime_link","setRoot":false}]}}""");
        Assert.Contains("1 sets", (await RunAsync(provider, "WarframeSetPartsImportJob")).Summary, StringComparison.Ordinal);
    }

    private static string DayPath(DateOnly day) => "/history/price_history_" + day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".json";

    private void Trades(DateOnly day, int price) => Answer(DayPath(day), string.Create(CultureInfo.InvariantCulture, $$"""
        {"Akjagara Prime Set":[{"volume":10,"wa_price":24,"order_type":"closed"},{"volume":10,"wa_price":900,"order_type":"sell"}],
         "Akjagara Prime Barrel":[{"volume":4,"wa_price":12.5,"order_type":"closed"}],
         "Arcane Energize":[{"volume":84,"wa_price":{{price}},"mod_rank":5,"order_type":"closed"},{"volume":237,"wa_price":7,"mod_rank":0,"order_type":"closed"}],
         "Ayatan Piv Sculpture":[{"volume":900,"wa_price":15,"order_type":"closed"}],
         "Not In The Catalogue":[{"volume":1,"wa_price":5,"order_type":"closed"}]}
        """));

    private void Orders(string path, int sell, int buy) => Answer(
        "/v2/orders/item/" + path,
        string.Create(CultureInfo.InvariantCulture, $$"""{"data":{"sell":[{"platinum":{{sell}} },{"platinum":{{sell + 5}} }],"buy":[{"platinum":{{buy}} }]} }"""));

    private void Answer(string path, string body)
    {
        var file = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(file, body);
        handler.Map(HttpMethod.Get, path, file);
    }

    private ServiceProvider CreateProvider(params (string Key, string Value)[] settings)
    {
        var builder = new ConfigurationBuilder();
        foreach (var name in new[]
        {
            "Ingestion.Shared", "Ingestion.WarframeMarket", "Worker.MarketplaceConfigurationSyncJob", "Worker.ConnectorPollingJob", "Worker.ReferencePriceJob",
            "Worker.Warframe", "Data.Queries",
        })
        {
            builder.AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", name + ".json"), optional: false);
        }

        var configuration = builder
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:VirtualEconomyIndex"] = fixture.ConnectionString,
                ["Warframe:MinimumItems"] = "3",
                ["Warframe:BatchSize"] = "2",
                ["Warframe:MaximumDays"] = "4",
                ["Connectors:WarframeMarket:RateLimit:TokenLimit"] = "1000",
                ["Connectors:RelicsRun:RateLimit:TokenLimit"] = "1000",
            })
            .AddInMemoryCollection(settings.ToDictionary(setting => setting.Key, setting => (string?)setting.Value))
            .Build();
        return fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<IConfiguration>(configuration);
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IHostApplicationLifetime, UnusedLifetime>();
            services.AddCacheInvalidationEventWriter();
            services.AddMarketplaceConfigurationSyncJob(configuration);
            services.AddWarframeMarketConnector(configuration);
            services.AddHttpClient("WarframeMarket").ConfigurePrimaryHttpMessageHandler(() => handler);
            services.AddHttpClient("RelicsRun").ConfigurePrimaryHttpMessageHandler(() => handler);
            services.AddPriceObservationWriter(configuration);
            services.AddMarketplaceListingSummaryWriter(configuration);
            services.AddObservationChangeWriter(configuration);
            services.AddVariantMatching(configuration);
            services.AddConnectorHealthRecorder(configuration);
            services.AddConnectorPollingJob(configuration);
            services.AddReferencePriceJob(configuration);
            new WarframeJobsModule().Register(services, configuration, null!);
            new WarframeSetQueryModule().Register(services, configuration, null!);
        });
    }

    private static async Task<JobStepResult> RunAsync(ServiceProvider provider, string jobName)
    {
        string? savedState = null;
        for (var step = 1; step <= 100; step++)
        {
            await using var scope = provider.CreateAsyncScope();
            var job = scope.ServiceProvider.GetServices<IBackgroundJob>()
                .Concat(scope.ServiceProvider.GetServices<IBackgroundJobSource>().SelectMany(source => source.CreateJobs()))
                .Single(candidate => candidate.Name == jobName);
            var result = await job.RunStepAsync(new JobStepContext(step, NowUtc, NowUtc.AddSeconds(200), NowUtc, null, savedState), CancellationToken.None);
            if (result.IsComplete)
            {
                return result;
            }

            savedState = result.SavedState;
        }

        throw new InvalidOperationException($"{jobName} did not complete in 100 steps.");
    }

    private async Task<decimal> ReadAsync(string statement)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
#pragma warning disable CA2100 // The statements are constants of this class.
        await using var command = new MySqlCommand(statement, connection);
#pragma warning restore CA2100
        return Convert.ToDecimal(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }

    private sealed class UnusedLifetime : IHostApplicationLifetime
    {
        public CancellationToken ApplicationStarted => CancellationToken.None;

        public CancellationToken ApplicationStopping => CancellationToken.None;

        public CancellationToken ApplicationStopped => CancellationToken.None;

        public void StopApplication() => throw new InvalidOperationException("A job asked to stop the application.");
    }
}
