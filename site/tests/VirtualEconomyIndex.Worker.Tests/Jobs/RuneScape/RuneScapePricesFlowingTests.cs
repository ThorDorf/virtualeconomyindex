using System.Globalization;
using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Ingestion.Connectors.RuneScapeWiki;
using VirtualEconomyIndex.Ingestion.History.Contract;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;
using VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.TradedValue;
using VirtualEconomyIndex.Worker.Jobs.MarketplaceConfigurationSyncJob;
using VirtualEconomyIndex.Worker.Jobs.RuneScapeCatalogueImportJob;
using VirtualEconomyIndex.Worker.Jobs.RuneScapeDailyVolumeJob;
using VirtualEconomyIndex.Worker.Jobs.RuneScapeHistoryImportJob;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.RuneScape;

/// <summary>
/// Both RuneScape games from the item list to the reference price and the backcast history, through the real connector and
/// the shipped configuration, with hand-written responses. The game's prices must arrive in coins, unconverted (URL-3).
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class RuneScapePricesFlowingTests(DatabaseFixture fixture) : IAsyncLifetime, IDisposable
{
    private string gameSlug = string.Empty;
    private string gameName = string.Empty;
    private string connectorName = string.Empty;
    private int daysPerRun;

    private static readonly DateTime NowUtc = DatabaseFixture.SampleNowUtc;

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(NowUtc));
    private readonly string folder = Directory.CreateTempSubdirectory("runescape-").FullName;
    private readonly RecordedResponseHandler handler = new();

    public void Dispose() => handler.Dispose();

    public Task InitializeAsync() => fixture.ResetAsync();

    public async Task DisposeAsync()
    {
        Directory.Delete(folder, recursive: true);
        await fixture.ResetAsync();
    }

    private string OfGame => $" JOIN item_variants AS variant ON variant.identifier = facts.variant_identifier JOIN games AS game ON game.identifier = variant.game_identifier AND game.slug = '{gameSlug}' ";

    [Theory]
    [InlineData("osrs", "OldSchoolRuneScape", "RuneScapeWiki", "/api/v1/osrs/", "timeseries?timestep=24h&id=")]
    [InlineData("rs3", "RuneScape3", "RuneScape3Wiki", "/api/v2/rs/", "timeseries?lookback=1y&id=")]
    public async Task PricesHistoryAndCatalogueArriveInTheCurrencyOfTheGame(string slug, string name, string connector, string address, string seriesPath)
    {
        (gameSlug, gameName, connectorName) = (slug, name, connector);
        var now = new DateTimeOffset(NowUtc).ToUnixTimeSeconds();
        var today = new DateTimeOffset(NowUtc.Date, TimeSpan.Zero);
        Answer(address + "mapping", """
            [{"id":554,"name":"Fire rune","members":false,"limit":25000,"lowalch":1,"highalch":2,"value":4},
             {"id":20011,"name":"3rd age axe","members":true,"value":55000},
             {"id":4151,"name":"Abyssal whip","members":true,"limit":70},
             {"id":4152,"name":"Abyssal whip","members":true}]
            """);
        Answer(address + "latest", string.Create(CultureInfo.InvariantCulture, $$$"""
            {"data":{"554":{"high":5,"highTime":{{{now}}},"low":4,"lowTime":{{{now}}} },
             "20011":{"high":8194000000,"highTime":{{{now}}},"low":8000000000,"lowTime":{{{now}}} },
             "4151":{"high":1500000,"highTime":{{{now}}},"low":null,"lowTime":null},
             "99999":{"high":7,"highTime":{{{now}}},"low":7,"lowTime":{{{now}}} } } }
            """));
        Answer(address + "24h", string.Create(CultureInfo.InvariantCulture, $$$"""
            {"data":{"554":{"avgHighPrice":5,"highPriceVolume":10,"lowPriceVolume":5},"20011":{"avgHighPrice":8194000000,"highPriceVolume":1},"4151":{"avgHighPrice":1500000,"highPriceVolume":400}},
             "timestamp":{{{today.AddDays(-3).ToUnixTimeSeconds()}}} }
            """));
        Answer(address + seriesPath + "20011", string.Create(CultureInfo.InvariantCulture, $$"""
            {"data":[{"timestamp":{{today.AddDays(-2).ToUnixTimeSeconds()}},"avgHighPrice":8100000000,"highPriceVolume":2,"lowPriceVolume":1}]}
            """));
        Answer(address + seriesPath + "4151", """{"error":"Not today."}""");
        Answer(address + seriesPath + "554", string.Create(CultureInfo.InvariantCulture, $$"""
            {"data":[{"timestamp":{{today.AddDays(-1).ToUnixTimeSeconds()}},"avgHighPrice":6,"highPriceVolume":2000}]}
            """));
        // One day in common with the trades is too little to trust the guide price, so it adds no days here.
        Answer("/exchange/history/rs/all?id=554", string.Create(CultureInfo.InvariantCulture, $$"""{"554":[{"id":"554","price":6,"volume":9,"timestamp":{{today.AddDays(-9).ToUnixTimeMilliseconds()}}}]}"""));
        // An item without a guide price keeps its trades.
        Answer("/exchange/history/rs/all?id=20011", "{}", HttpStatusCode.NotFound);
        await using var provider = CreateProvider();

        await RunAsync(provider, "MarketplaceConfigurationSyncJob");
        var import = await RunAsync(provider, gameName + "CatalogueImportJob");
        Assert.Contains("4 added", import.Summary, StringComparison.Ordinal);
        Assert.Equal(3m, await ReadAsync("SELECT item_count FROM item_categories WHERE slug = 'members-items'"));
        Assert.Equal(1m, await ReadAsync("SELECT COUNT(*) FROM items WHERE slug = 'abyssal-whip-2' AND source_key = '4152' AND default_variant_identifier IS NOT NULL"));

        // The same list again changes nothing.
        Assert.Contains("0 added, 0 changed", (await RunAsync(provider, gameName + "CatalogueImportJob")).Summary, StringComparison.Ordinal);

        // A picture that is not one of ours goes; a drawing that is named in the configuration comes.
        await ReadAsync("UPDATE items SET image_source_url = '/images/other.svg' WHERE source_key = '4151'; SELECT ROW_COUNT()");
        Assert.Contains("0 added, 1 changed", (await RunAsync(provider, gameName + "CatalogueImportJob")).Summary, StringComparison.Ordinal);
        Assert.Equal(0m, await ReadAsync("SELECT COUNT(*) FROM items WHERE source_key = '4151' AND image_source_url IS NOT NULL"));

        var poll = await RunAsync(provider, JobScheduleReader.ConnectorPollingJobNamePrefix + connectorName);
        Assert.Contains("matched=3 unmatched=1 invalid=0 changed=3 rejected=0 unconvertible=0", poll.Summary, StringComparison.Ordinal);
        await RunAsync(provider, "ReferencePriceJob");
        Assert.Equal(8194000000m, await ReadAsync("SELECT MAX(facts.price) FROM reference_prices AS facts" + OfGame));
        Assert.Equal(5m, await ReadAsync("SELECT MIN(facts.price) FROM reference_prices AS facts" + OfGame));

        // One item per run, first those on a price list page, then the highest traded value; an item without a usable answer is passed for a day, one without history for good.
        Assert.Contains("Item 554: 1 days", (await RunAsync(provider, gameName + "HistoryImportJob")).Summary, StringComparison.Ordinal);
        Assert.Contains("Item 20011: 1 days", (await RunAsync(provider, gameName + "HistoryImportJob")).Summary, StringComparison.Ordinal);
        Assert.Contains("Item 4151: no usable answer", (await RunAsync(provider, gameName + "HistoryImportJob")).Summary, StringComparison.Ordinal);
        Assert.StartsWith("Every item", (await RunAsync(provider, gameName + "HistoryImportJob")).Summary, StringComparison.Ordinal);
        Assert.Equal(1m, await ReadAsync("UPDATE job_state SET updated_at_utc = updated_at_utc - INTERVAL 2 DAY WHERE job_name = '" + gameName + "HistoryImportFailed'; SELECT ROW_COUNT()"));
        Answer(address + seriesPath + "4151", """{"data":[]}""");
        Assert.Contains("Item 4151: 0 days", (await RunAsync(provider, gameName + "HistoryImportJob")).Summary, StringComparison.Ordinal);
        Assert.StartsWith("Every item", (await RunAsync(provider, gameName + "HistoryImportJob")).Summary, StringComparison.Ordinal);

        // What an earlier version imported is imported once more.
        await ReadAsync("UPDATE source_price_daily AS facts" + OfGame + "SET facts.imported_at_utc = facts.imported_at_utc - INTERVAL 1 DAY WHERE facts.price_amount = 6; SELECT ROW_COUNT()");
        Assert.Contains("Item 554: 1 days", (await RunAsync(provider, gameName + "HistoryImportJob")).Summary, StringComparison.Ordinal);
        Assert.StartsWith("Every item", (await RunAsync(provider, gameName + "HistoryImportJob")).Summary, StringComparison.Ordinal);

        // Our own closes of today, as the daily rollup writes them. The past keeps the averages of the exchange.
        await ReadAsync("INSERT INTO reference_price_daily (variant_identifier, price_date, open_price, high_price, low_price, close_price, marketplace_count, total_quantity, listed_value, history_basis) "
            + string.Create(CultureInfo.InvariantCulture, $"SELECT facts.variant_identifier, '{today:yyyy-MM-dd}', facts.price, facts.price, facts.price, facts.price, 1, 1, 0, 'Archive' FROM reference_prices AS facts")
            + OfGame + "WHERE facts.price > 0; SELECT ROW_COUNT()");
        Assert.StartsWith("2 variants, 3 backcast days written, 0 prices without", (await RunAsync(provider, "HistoryBackcastJob")).Summary, StringComparison.Ordinal);
        Assert.Equal(8100000000m, await ReadAsync("SELECT MAX(facts.close_price) FROM reference_price_daily AS facts" + OfGame + "WHERE facts.history_basis = 'Backcast'"));
        Assert.Equal(6m, await ReadAsync("SELECT MIN(facts.close_price) FROM reference_price_daily AS facts" + OfGame + "WHERE facts.history_basis = 'Backcast'"));

        // The trades of the day are stored next to the imported ones, and both count for the index: 1 of 8194000000, 400 of 1500000, 15 of 5.
        await RunAsync(provider, gameName + "DailyVolumeJob");
        await RunAsync(provider, gameName + "DailyVolumeJob");
        Assert.Equal(3m, await ReadAsync("SELECT COUNT(*) FROM source_price_daily AS facts" + OfGame + "WHERE facts.source_name = 'GrandExchangeDailyVolume' AND facts.currency_code = 'XXX' AND facts.price_date = '" + today.AddDays(-3).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "'"));
        await using var scope = provider.CreateAsyncScope();
        var definition = IndexDefinitionOptions.Read(provider.GetRequiredService<IConfiguration>(), gameSlug + "-100")!;
        var rule = scope.ServiceProvider.GetServices<IIndexSelectionRule>().Single(candidate => candidate.SelectionRuleName == definition.SelectionRule);

        // Two of 100 items is no basket yet.
        Assert.Empty(await rule.SelectAsync(definition, 1, DateOnly.FromDateTime(NowUtc), CancellationToken.None));
        definition.ConstituentCount = 2;
        var selected = await rule.SelectAsync(definition, 1, DateOnly.FromDateTime(NowUtc), CancellationToken.None);
        Assert.Equal([1083133333.3333m, 402.5m], selected.Select(candidate => Math.Round(candidate.WeightingValue, 4)));
    }

    [Theory]
    [InlineData("osrs", "OldSchoolRuneScape", "RuneScapeWiki", "/api/v1/osrs/", "timeseries?timestep=24h&id=")]
    [InlineData("rs3", "RuneScape3", "RuneScape3Wiki", "/api/v2/rs/", "timeseries?lookback=1y&id=")]
    public async Task Whole_days_of_every_item_come_first_and_only_the_items_without_one_are_requested_alone(string slug, string name, string connector, string address, string seriesPath)
    {
        (gameSlug, gameName, connectorName, daysPerRun) = (slug, name, connector, 100);
        var now = new DateTimeOffset(NowUtc).ToUnixTimeSeconds();
        var today = new DateTimeOffset(NowUtc.Date, TimeSpan.Zero);
        Answer(address + "mapping", """
            [{"id":554,"name":"Fire rune"},{"id":20011,"name":"3rd age axe","members":true},{"id":4151,"name":"Abyssal whip","members":true},{"id":4152,"name":"Abyssal whip","members":true}]
            """);
        Answer(address + "latest", string.Create(CultureInfo.InvariantCulture, $$$"""
            {"data":{"554":{"high":5,"highTime":{{{now}}} },"20011":{"high":8194000000,"highTime":{{{now}}} },"4151":{"high":1500000,"highTime":{{{now}}} } } }
            """));
        Answer(address + "24h", string.Create(CultureInfo.InvariantCulture, $$$"""{"data":{},"timestamp":{{{today.AddDays(-2).ToUnixTimeSeconds()}}} }"""));
        Answer(address + seriesPath + "20011", """{"data":[]}""");
        AnswerDay(address, -2, today.AddDays(-2), """ "554":{"avgHighPrice":6,"highPriceVolume":10,"lowPriceVolume":5},"4151":{"avgLowPrice":1400000,"lowPriceVolume":4},"99999":{"avgHighPrice":7,"highPriceVolume":1}""");
        AnswerDay(address, -3, today.AddDays(-4), string.Empty);
        AnswerDay(address, -4, today.AddDays(-4), """ "554":{"avgHighPrice":7,"highPriceVolume":20}""");
        await using var provider = CreateProvider();
        await RunAsync(provider, "MarketplaceConfigurationSyncJob");
        Assert.Equal("No item is listed yet.", (await RunAsync(provider, gameName + "HistoryImportJob")).Summary);
        await RunAsync(provider, gameName + "CatalogueImportJob");
        await RunAsync(provider, JobScheduleReader.ConnectorPollingJobNamePrefix + connectorName);

        var first = await RunAsync(provider, gameName + "HistoryImportJob");
        Assert.Equal(string.Create(CultureInfo.InvariantCulture, $"Day {today.AddDays(-2):yyyy-MM-dd}: 2 items. Day {today.AddDays(-3):yyyy-MM-dd}: no usable answer, tried again later."), first.Summary);
        Assert.Equal(string.Create(CultureInfo.InvariantCulture, $"Day {today.AddDays(-4):yyyy-MM-dd}: 1 items."), (await RunAsync(provider, gameName + "HistoryImportJob")).Summary);
        Assert.Contains("Item 20011: 0 days", (await RunAsync(provider, gameName + "HistoryImportJob")).Summary, StringComparison.Ordinal);
        Assert.StartsWith("Every item", (await RunAsync(provider, gameName + "HistoryImportJob")).Summary, StringComparison.Ordinal);
        Assert.Equal(3m, await ReadAsync("SELECT COUNT(*) FROM source_price_daily AS facts" + OfGame + "WHERE facts.source_name = '" + connectorName + "' AND facts.price_kind = 'AverageSale'"));
        Assert.Equal(1400000m, await ReadAsync("SELECT MAX(facts.price_amount) FROM source_price_daily AS facts" + OfGame));
        Assert.Equal(15m, await ReadAsync("SELECT facts.volume FROM source_price_daily AS facts" + OfGame + "WHERE facts.price_amount = 6"));
    }

    private void AnswerDay(string address, int daysFromToday, DateTimeOffset answeredDay, string rows) =>
        Answer(
            string.Create(CultureInfo.InvariantCulture, $"{address}24h?timestamp={new DateTimeOffset(NowUtc.Date, TimeSpan.Zero).AddDays(daysFromToday).ToUnixTimeSeconds()}"),
            "{\"data\":{" + rows + "},\"timestamp\":" + answeredDay.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture) + "}");

    [Fact]
    public async Task A_paused_source_and_a_missing_game_fail_so_the_import_is_tried_again()
    {
        (gameSlug, gameName, connectorName) = ("osrs", "OldSchoolRuneScape", "RuneScapeWiki");
        await using var provider = CreateProvider();
        await RunAsync(provider, "MarketplaceConfigurationSyncJob");
        await using var scope = provider.CreateAsyncScope();
        var context = new JobStepContext(1, NowUtc, NowUtc.AddSeconds(200), NowUtc, null, null);

        var paused = ActivatorUtilities.CreateInstance<RuneScapeCatalogueImportJob>(scope.ServiceProvider, gameName, new PausedItemClient());
        await Assert.ThrowsAsync<ConnectorPausedException>(() => paused.RunStepAsync(context, CancellationToken.None));

        scope.ServiceProvider.GetRequiredService<IOptionsMonitor<RuneScapeCatalogueImportJobOptions>>().Get(gameName).GameSlug = "unknown";
        var withoutGame = ActivatorUtilities.CreateInstance<RuneScapeCatalogueImportJob>(scope.ServiceProvider, gameName, new PausedItemClient());
        await Assert.ThrowsAsync<CatalogueImportException>(() => withoutGame.RunStepAsync(context, CancellationToken.None));
    }

    private void Answer(string path, string body, HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        var file = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(file, body);
        handler.Map(HttpMethod.Get, path, file, statusCode);
    }

    private ServiceProvider CreateProvider()
    {
        var builder = new ConfigurationBuilder();
        foreach (var name in new[]
        {
            "Ingestion.Shared", "Ingestion.RuneScapeWiki", "Ingestion.RuneScape3Wiki", "Worker.MarketplaceConfigurationSyncJob", "Worker.ConnectorPollingJob", "Worker.ReferencePriceJob",
            "Worker.HistoryBackcastJob", "Worker.OldSchoolRuneScapeCatalogueImportJob", "Worker.OldSchoolRuneScapeHistoryImportJob",
            "Worker.OldSchoolRuneScapeDailyVolumeJob", "Worker.IndexOsrs100",
            "Worker.RuneScape3CatalogueImportJob", "Worker.RuneScape3HistoryImportJob", "Worker.RuneScape3DailyVolumeJob", "Worker.IndexRs3100",
        })
        {
            builder.AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", name + ".json"), optional: false);
        }

        var configuration = builder
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:VirtualEconomyIndex"] = fixture.ConnectionString,
                ["HistoryBackcast:MinimumPriceDays"] = "1",
                [$"CatalogueImport:{gameName}:MinimumItems"] = "4",
                [$"CatalogueImport:{gameName}:BatchSize"] = "2",
                [$"Indexes:Definitions:{gameSlug}-100:Rule:MinimumTradedDays"] = "2",
                [$"Indexes:Definitions:{gameSlug}-100:Rule:MinimumHistoryDays"] = "2",
                [$"Connectors:{connectorName}:RateLimit:TokenLimit"] = "1000",
                [$"HistoryImport:{gameName}:ItemsPerRun"] = "1",
                [$"HistoryImport:{gameName}:ImportVersion"] = "2",
                [$"HistoryImport:{gameName}:MaximumDays"] = daysPerRun > 0 ? "4" : "365",
                [$"HistoryImport:{gameName}:DaysPerRun"] = daysPerRun.ToString(CultureInfo.InvariantCulture),
                [$"HistoryImport:{gameName}:SecondsBetweenItems"] = "0",
                [$"ItemPriceLists:Games:{gameSlug}:Lists:runes:Items:0:Name"] = "Fire rune",
            })
            .Build();
        return fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<IConfiguration>(configuration);
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IHostApplicationLifetime, UnusedLifetime>();
            services.AddCacheInvalidationEventWriter();
            services.AddMarketplaceConfigurationSyncJob(configuration);
            services.AddRuneScapeWikiConnector(configuration);
            services.AddHttpClient(connectorName).ConfigurePrimaryHttpMessageHandler(() => handler);
            services.AddPriceObservationWriter(configuration);
            services.AddMarketplaceListingSummaryWriter(configuration);
            services.AddObservationChangeWriter(configuration);
            services.AddVariantMatching(configuration);
            services.AddConnectorHealthRecorder(configuration);
            services.AddConnectorPollingJob(configuration);
            services.AddReferencePriceJob(configuration);
            services.AddRuneScapeCatalogueImportJob(configuration);
            services.AddRuneScapeHistoryImportJob(configuration);
            services.AddHistoryBackcastJob(configuration);
            services.AddRuneScapeDailyVolumeJob(configuration);
            new TradedValueModule().Register(services, configuration, null!);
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
#pragma warning disable CA2100 // The statements are constants of this class with the slug of the game.
        await using var command = new MySqlCommand(statement, connection);
#pragma warning restore CA2100
        return Convert.ToDecimal(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }

    private sealed class PausedItemClient : IRuneScapeWikiItemClient
    {
        public Task<IReadOnlyList<RuneScapeWikiItem>> GetItemsAsync(string connectorName, CancellationToken cancellationToken) =>
            throw new ConnectorPausedException("RuneScapeWiki", NowUtc.AddMinutes(10), 429);

        public Task<RuneScapeWikiDailyTrades> GetDailyTradesOfDayAsync(string connectorName, DateOnly day, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<RuneScapeWikiDailyTrades> GetDailyTradesAsync(string connectorName, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<SourceDailyPoint>> GetDailySeriesAsync(string connectorName, int itemIdentifier, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<SourceDailyPoint>> GetGuideSeriesAsync(string connectorName, int itemIdentifier, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class UnusedLifetime : IHostApplicationLifetime
    {
        public CancellationToken ApplicationStarted => CancellationToken.None;

        public CancellationToken ApplicationStopping => CancellationToken.None;

        public CancellationToken ApplicationStopped => CancellationToken.None;

        public void StopApplication() => throw new InvalidOperationException("A job asked to stop the application.");
    }
}
