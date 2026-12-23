using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Ingestion.Connectors.EveSwaggerInterface;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;
using VirtualEconomyIndex.Worker.Jobs.EveOnline;
using VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.TradedValue;
using VirtualEconomyIndex.Worker.Jobs.MarketplaceConfigurationSyncJob;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.EveOnline;

/// <summary>
/// EVE Online from the item list to the reference price, the history and the index, through the real connectors and the
/// shipped configuration, with hand-written responses. The prices must arrive in ISK, unconverted (URL-3).
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class EveOnlinePricesFlowingTests(DatabaseFixture fixture) : IAsyncLifetime, IDisposable
{
    private const string OfGame = " JOIN item_variants AS variant ON variant.identifier = facts.variant_identifier JOIN games AS game ON game.identifier = variant.game_identifier AND game.slug = 'eve' ";

    private static readonly string[] ClientNames = ["EveJita", "EveAmarr"];

    private static readonly DateTime NowUtc = DatabaseFixture.SampleNowUtc;

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(NowUtc));
    private readonly string folder = Directory.CreateTempSubdirectory("eve-").FullName;
    private readonly RecordedResponseHandler handler = new();

    public void Dispose() => handler.Dispose();

    public Task InitializeAsync() => fixture.ResetAsync();

    public async Task DisposeAsync()
    {
        Directory.Delete(folder, recursive: true);
        await fixture.ResetAsync();
    }

    [Fact]
    public async Task PricesHistoryAndIndexArriveInIsk()
    {
        Answer("/latest/markets/groups/", "[4,5,1857]");
        Answer("/latest/markets/groups/4/", """{"market_group_id":4,"name":"Ships","types":[]}""");
        Answer("/latest/markets/groups/5/", """{"market_group_id":5,"name":"Standard Frigates","parent_group_id":4,"types":[587]}""");
        Answer("/latest/markets/groups/1857/", """{"market_group_id":1857,"name":"Minerals","types":[34]}""");
        handler.Map(HttpMethod.Post, "/latest/universe/names/", WriteFile("""[{"id":34,"name":"Tritanium"},{"id":587,"name":"Rifter"}]"""));
        Answer("/latest/markets/10000002/orders/?order_type=all&page=1", """
            [{"type_id":34,"location_id":60003760,"is_buy_order":false,"price":4.11,"volume_remain":1000},
             {"type_id":34,"location_id":60003760,"is_buy_order":true,"price":3.9,"volume_remain":500},
             {"type_id":587,"location_id":60003760,"is_buy_order":false,"price":512000.5,"volume_remain":3}]
            """);
        Answer("/latest/markets/19000001/orders/?order_type=all&page=1", "[]");
        var yesterday = NowUtc.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        Answer("/latest/markets/10000002/history/?type_id=34", $$"""[{"average":4.05,"date":"{{yesterday}}","highest":4.2,"lowest":3.9,"order_count":2100,"volume":7116342270}]""");
        Answer("/latest/markets/10000002/history/?type_id=587", $$"""[{"average":500000,"date":"{{yesterday}}","highest":600000,"lowest":400000,"order_count":10,"volume":20}]""");
        await using var provider = CreateProvider();

        await RunAsync(provider, "MarketplaceConfigurationSyncJob");
        await using (var scopeOfShortStep = provider.CreateAsyncScope())
        {
            var job = scopeOfShortStep.ServiceProvider.GetServices<IBackgroundJob>().OfType<EveOnlineCatalogueImportJob>().Single();
            Assert.False((await job.RunStepAsync(new JobStepContext(1, NowUtc, NowUtc, NowUtc, null, null), CancellationToken.None)).IsComplete);
        }

        Assert.Contains("2 added", (await RunAsync(provider, "EveOnlineCatalogueImportJob")).Summary, StringComparison.Ordinal);
        Assert.Equal(10m, await ReadAsync("SELECT COUNT(*) FROM marketplace_variant_mappings AS facts" + OfGame));
        Assert.Equal(2m, await ReadAsync("SELECT COUNT(*) FROM item_categories AS category JOIN games AS game ON game.identifier = category.game_identifier AND game.slug = 'eve' WHERE category.name IN ('Ships', 'Minerals')"));

        var poll = await RunAsync(provider, JobScheduleReader.ConnectorPollingJobNamePrefix + "EveJita");
        Assert.Contains("matched=2 unmatched=0 invalid=0 changed=2 rejected=0 unconvertible=0", poll.Summary, StringComparison.Ordinal);
        await RunAsync(provider, "ReferencePriceJob");
        Assert.Equal(4.11m, await ReadAsync("SELECT MIN(facts.price) FROM reference_prices AS facts" + OfGame));

        Assert.Equal("2 items asked for, 2 days stored, 0 items without a usable answer.", (await RunAsync(provider, "EveOnlineHistoryImportJob")).Summary);
        await ReadAsync("INSERT INTO reference_price_daily (variant_identifier, price_date, open_price, high_price, low_price, close_price, marketplace_count, total_quantity, listed_value, history_basis) "
            + string.Create(CultureInfo.InvariantCulture, $"SELECT facts.variant_identifier, '{NowUtc:yyyy-MM-dd}', facts.price, facts.price, facts.price, facts.price, 1, 0, 0, 'Archive' FROM reference_prices AS facts")
            + OfGame + "WHERE facts.price > 0; SELECT ROW_COUNT()");
        Assert.StartsWith("2 variants, 2 backcast days written", (await RunAsync(provider, "HistoryBackcastJob")).Summary, StringComparison.Ordinal);

        await using var scope = provider.CreateAsyncScope();
        var definition = IndexDefinitionOptions.Read(provider.GetRequiredService<IConfiguration>(), "eve-100")!;
        definition.ConstituentCount = 2;
        var rule = scope.ServiceProvider.GetServices<IIndexSelectionRule>().Single(candidate => candidate.SelectionRuleName == definition.SelectionRule);
        Assert.Equal(2, (await rule.SelectAsync(definition, 1, DateOnly.FromDateTime(NowUtc), CancellationToken.None)).Count);
    }

    [Fact]
    public async Task AnItemListThatTakesLongerThanAStepIsReadInSeveral()
    {
        Answer("/latest/markets/groups/", "[4,1857]");
        Answer("/latest/markets/groups/4/", """{"market_group_id":4,"name":"Ships","types":[587]}""");
        Answer("/latest/markets/groups/1857/", """{"market_group_id":1857,"name":"Minerals","types":[34]}""");
        handler.Map(HttpMethod.Post, "/latest/universe/names/", WriteFile("""[{"id":34,"name":"Tritanium"},{"id":587,"name":"Rifter"}]"""));
        await using var provider = CreateProvider();
        await RunAsync(provider, "MarketplaceConfigurationSyncJob");
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetServices<IBackgroundJob>().Single(candidate => candidate.Name == "EveOnlineCatalogueImportJob");

        var first = await job.RunStepAsync(new JobStepContext(1, NowUtc, NowUtc.AddSeconds(10), NowUtc, null, null), CancellationToken.None);

        Assert.False(first.IsComplete);
        Assert.Equal(0m, await ReadAsync("SELECT COUNT(*) FROM items AS item JOIN games AS game ON game.identifier = item.game_identifier AND game.slug = 'eve'"));
        var second = await job.RunStepAsync(new JobStepContext(2, NowUtc, NowUtc.AddSeconds(200), NowUtc, null, first.SavedState), CancellationToken.None);
        Assert.Contains("2 added", second.Summary, StringComparison.Ordinal);
    }

    private void Answer(string path, string body) => handler.Map(HttpMethod.Get, path, WriteFile(body));

    private string WriteFile(string body)
    {
        var file = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(file, body);
        return file;
    }

    private ServiceProvider CreateProvider()
    {
        var builder = new ConfigurationBuilder();
        foreach (var name in new[]
        {
            "Ingestion.Shared", "Ingestion.EveSwaggerInterface", "Worker.MarketplaceConfigurationSyncJob", "Worker.ConnectorPollingJob", "Worker.ReferencePriceJob",
            "Worker.HistoryBackcastJob", "Worker.EveOnline",
        })
        {
            builder.AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", name + ".json"), optional: false);
        }

        var configuration = builder
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:VirtualEconomyIndex"] = fixture.ConnectionString,
                ["HistoryBackcast:MinimumPriceDays"] = "1",
                ["EveOnline:MinimumItems"] = "2",
                ["EveOnline:BatchSize"] = "1",
                ["EveOnline:SecondsPerHistoryBatch"] = "0",
                ["Indexes:Definitions:eve-100:Rule:MinimumTradedDays"] = "1",
                ["Indexes:Definitions:eve-100:Rule:MinimumHistoryDays"] = "2",
            })
            .Build();
        return fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<IConfiguration>(configuration);
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IHostApplicationLifetime, UnusedLifetime>();
            services.AddCacheInvalidationEventWriter();
            services.AddMarketplaceConfigurationSyncJob(configuration);
            services.AddEveSwaggerInterfaceConnectors(configuration);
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
            services.AddEveOnlineJobs(configuration);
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
