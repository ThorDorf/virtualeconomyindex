using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Ingestion.Connectors.Universalis;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;
using VirtualEconomyIndex.Worker.Jobs.FinalFantasy14;
using VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.TradedValue;
using VirtualEconomyIndex.Worker.Jobs.MarketplaceConfigurationSyncJob;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.FinalFantasy14;

/// <summary>
/// Final Fantasy XIV from the item list to the reference price, the history and the index, through the real connectors and the
/// shipped configuration, with hand-written responses. The prices must arrive in gil, unconverted (URL-3).
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class FinalFantasy14PricesFlowingTests(DatabaseFixture fixture) : IAsyncLifetime, IDisposable
{
    private const string OfGame = " JOIN item_variants AS variant ON variant.identifier = facts.variant_identifier JOIN games AS game ON game.identifier = variant.game_identifier AND game.slug = 'ffxiv' ";

    private const string ItemSheet = "/api/sheet/Item?fields=Name,CanBeHq,LevelItem@as(raw),ItemSearchCategory.Name,ItemSearchCategory.Category,AdditionalData.Color,AdditionalData.IsMetallic&limit=500&after=";

    private static readonly string[] ClientNames = ["XivApi", "UniversalisAether", "UniversalisLight", "UniversalisMana", "UniversalisMateria"];

    private static readonly DateTime NowUtc = DatabaseFixture.SampleNowUtc;

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(NowUtc));
    private readonly string folder = Directory.CreateTempSubdirectory("ffxiv-").FullName;
    private readonly RecordedResponseHandler handler = new();

    public void Dispose() => handler.Dispose();

    public Task InitializeAsync() => fixture.ResetAsync();

    public async Task DisposeAsync()
    {
        Directory.Delete(folder, recursive: true);
        await fixture.ResetAsync();
    }

    [Fact]
    public async Task PricesOfBothQualitiesHistoryAndIndexArriveInGil()
    {
        var now = new DateTimeOffset(NowUtc).ToUnixTimeMilliseconds();
        var yesterday = new DateTimeOffset(NowUtc.Date, TimeSpan.Zero).AddHours(-12).ToUnixTimeSeconds();
        Answer("/api/v2/marketable", "[2,5057]");
        Answer(ItemSheet + "0", """
            {"rows":[
             {"row_id":2,"fields":{"Name":"Fire Shard","CanBeHq":false,"LevelItem@as(raw)":1,"ItemSearchCategory":{"row_id":58,"fields":{"Name":"Crystals","Category":3}}}},
             {"row_id":5057,"fields":{"Name":"Iron Ingot","CanBeHq":true,"LevelItem@as(raw)":14,"ItemSearchCategory":{"row_id":48,"fields":{"Name":"Metal","Category":3}}}}]}
            """);
        Answer(ItemSheet + "5057", """{"rows":[]}""");
        foreach (var (dataCentre, price) in new[] { ("Aether", "90"), ("Light", "100"), ("Mana", "110"), ("Materia", "400") })
        {
            var body = """
                {"results":[
                 {"itemId":2,"nq":{"minListing":{"dc":{"price":PRICE}},"dailySaleVelocity":{"dc":{"quantity":5000}}},"hq":{"minListing":{}},"worldUploadTimes":[{"worldId":1,"timestamp":UPLOADED}]},
                 {"itemId":5057,"nq":{"minListing":{"dc":{"price":PRICE0}}},"hq":{"minListing":{"dc":{"price":PRICE5}}},"worldUploadTimes":[{"worldId":1,"timestamp":UPLOADED}]}],
                 "failedItems":[]}
                """;
            Answer(
                $"/api/v2/aggregated/{dataCentre}/2,5057",
                body.Replace("PRICE", price, StringComparison.Ordinal).Replace("UPLOADED", now.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
        }

        Answer("/api/v2/history/Light/2,5057?entriesWithin=7862400&entriesToReturn=9999", string.Create(CultureInfo.InvariantCulture, $$$"""
            {"items":{
             "2":{"itemID":2,"entries":[{"hq":false,"pricePerUnit":95,"quantity":400,"timestamp":{{{yesterday}}}},{"hq":false,"pricePerUnit":105,"quantity":600,"timestamp":{{{yesterday}}}}]},
             "5057":{"itemID":5057,"entries":[{"hq":true,"pricePerUnit":2000,"quantity":3,"timestamp":{{{yesterday}}}}]} } }
            """));
        await using var provider = CreateProvider();

        await RunAsync(provider, "MarketplaceConfigurationSyncJob");
        Assert.Contains("2 added", (await RunAsync(provider, "FinalFantasy14CatalogueImportJob")).Summary, StringComparison.Ordinal);
        Assert.Contains("0 added, 0 changed", (await RunAsync(provider, "FinalFantasy14CatalogueImportJob")).Summary, StringComparison.Ordinal);
        Assert.Equal(12m, await ReadAsync("SELECT COUNT(*) FROM marketplace_variant_mappings AS facts" + OfGame));
        Assert.Equal(2m, await ReadAsync("SELECT COUNT(DISTINCT variant.slug) FROM item_variants AS variant JOIN games AS game ON game.identifier = variant.game_identifier AND game.slug = 'ffxiv' WHERE variant.slug IN ('normal-quality', 'high-quality')"));

        foreach (var dataCentre in new[] { "Aether", "Light", "Mana", "Materia" })
        {
            var poll = await RunAsync(provider, JobScheduleReader.ConnectorPollingJobNamePrefix + "Universalis" + dataCentre);
            Assert.Contains("matched=3 unmatched=0 invalid=0 changed=3 rejected=0 unconvertible=0", poll.Summary, StringComparison.Ordinal);
        }

        // One data centre is far more expensive than the others. It does not count, and the median of the other three is the price.
        await RunAsync(provider, "ReferencePriceJob");
        Assert.Equal(100m, await ReadAsync("SELECT MIN(facts.price) FROM reference_prices AS facts" + OfGame));
        Assert.Equal(1005m, await ReadAsync("SELECT MAX(facts.price) FROM reference_prices AS facts" + OfGame));

        Assert.Equal("3 items asked for, 2 days stored, 0 items without a usable answer.", (await RunAsync(provider, "FinalFantasy14HistoryImportJob")).Summary);
        Assert.Equal(1000m, await ReadAsync("SELECT MAX(facts.volume) FROM source_price_daily AS facts" + OfGame + "WHERE facts.source_name = 'UniversalisSales' AND facts.currency_code = 'XXX'"));
        await ReadAsync("INSERT INTO reference_price_daily (variant_identifier, price_date, open_price, high_price, low_price, close_price, marketplace_count, total_quantity, listed_value, history_basis) "
            + string.Create(CultureInfo.InvariantCulture, $"SELECT facts.variant_identifier, '{NowUtc:yyyy-MM-dd}', facts.price, facts.price, facts.price, facts.price, 4, 0, 0, 'Archive' FROM reference_prices AS facts")
            + OfGame + "WHERE facts.price > 0; SELECT ROW_COUNT()");
        Assert.StartsWith("2 variants, 2 backcast days written", (await RunAsync(provider, "HistoryBackcastJob")).Summary, StringComparison.Ordinal);

        await using var scope = provider.CreateAsyncScope();
        var definition = IndexDefinitionOptions.Read(provider.GetRequiredService<IConfiguration>(), "ffxiv-100")!;
        definition.ConstituentCount = 2;
        var rule = scope.ServiceProvider.GetServices<IIndexSelectionRule>().Single(candidate => candidate.SelectionRuleName == definition.SelectionRule);
        Assert.Equal(2, (await rule.SelectAsync(definition, 1, DateOnly.FromDateTime(NowUtc), CancellationToken.None)).Count);
    }

    private void Answer(string path, string body)
    {
        var file = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(file, body);
        handler.Map(HttpMethod.Get, path, file);
    }

    private ServiceProvider CreateProvider()
    {
        var builder = new ConfigurationBuilder();
        foreach (var name in new[]
        {
            "Ingestion.Shared", "Ingestion.Universalis", "Worker.MarketplaceConfigurationSyncJob", "Worker.ConnectorPollingJob", "Worker.ReferencePriceJob",
            "Worker.HistoryBackcastJob", "Worker.FinalFantasy14",
        })
        {
            builder.AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", name + ".json"), optional: false);
        }

        var configuration = builder
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:VirtualEconomyIndex"] = fixture.ConnectionString,
                ["HistoryBackcast:MinimumPriceDays"] = "1",
                ["FinalFantasy14:MinimumItems"] = "2",
                ["FinalFantasy14:BatchSize"] = "1",
                ["Indexes:Definitions:ffxiv-100:Rule:MinimumTradedDays"] = "1",
                ["HistoryBackcast:MinimumPriceDays"] = "1",
                ["Indexes:Definitions:ffxiv-100:Rule:MinimumHistoryDays"] = "2",
            })
            .Build();
        return fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<IConfiguration>(configuration);
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IHostApplicationLifetime, UnusedLifetime>();
            services.AddCacheInvalidationEventWriter();
            services.AddMarketplaceConfigurationSyncJob(configuration);
            services.AddUniversalisConnectors(configuration);
            foreach (var name in ClientNames)
            {
                services.AddHttpClient(name).ConfigurePrimaryHttpMessageHandler(() => handler);
            }

            services.AddPriceObservationWriter(configuration);
            services.AddMarketplaceListingSummaryWriter(configuration);
            services.AddObservationChangeWriter(configuration);
            services.AddVariantMatching(configuration);
            services.AddConnectorHealthRecorder(configuration);
            services.AddConnectorPollingJob(configuration);
            services.AddReferencePriceJob(configuration);
            services.AddFinalFantasy14Jobs(configuration);
            services.AddHistoryBackcastJob(configuration);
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
