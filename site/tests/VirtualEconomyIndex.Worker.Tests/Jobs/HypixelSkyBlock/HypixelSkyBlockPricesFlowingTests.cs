using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Ingestion.Connectors.HypixelSkyBlock;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;
using VirtualEconomyIndex.Worker.Jobs.HypixelSkyBlockCatalogueImportJob;
using VirtualEconomyIndex.Worker.Jobs.MarketplaceConfigurationSyncJob;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.HypixelSkyBlock;

/// <summary>Hypixel SkyBlock from the shipped item list to the reference price in coins, through the real connector, with a hand-written answer.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class HypixelSkyBlockPricesFlowingTests(DatabaseFixture fixture) : IAsyncLifetime, IDisposable
{
    private const string ItemListFile = "Ingestion.Game.HypixelSkyBlock.json";
    private const string OfGame = " FROM reference_prices AS facts JOIN item_variants AS variant ON variant.identifier = facts.variant_identifier JOIN items AS item ON item.identifier = variant.item_identifier WHERE item.name = ";

    private static readonly DateTime NowUtc = DatabaseFixture.SampleNowUtc;

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(NowUtc));
    private readonly string folder = Directory.CreateTempSubdirectory("skyblock-").FullName;
    private readonly RecordedResponseHandler handler = new();

    public void Dispose() => handler.Dispose();

    public Task InitializeAsync() => fixture.ResetAsync();

    public async Task DisposeAsync()
    {
        Directory.Delete(folder, recursive: true);
        await fixture.ResetAsync();
    }

    [Fact]
    public async Task EveryListedItemIsImportedAndPricesArriveInCoins()
    {
        var answer = Path.Combine(folder, "bazaar.json");
        await File.WriteAllTextAsync(answer, string.Create(CultureInfo.InvariantCulture, $$$"""
            {"lastUpdated":{{{new DateTimeOffset(NowUtc).ToUnixTimeMilliseconds()}}},"products":{
             "ENCHANTED_DIAMOND":{"buy_summary":[{"pricePerUnit":1464.1}],"sell_summary":[{"pricePerUnit":1261.7}],"quick_status":{"buyMovingWeek":5000,"buyVolume":100}},
             "LOG:2":{"buy_summary":[{"pricePerUnit":28.9}],"sell_summary":[],"quick_status":{"buyMovingWeek":5000,"buyVolume":100}}
             }}
            """));
        handler.Map(HttpMethod.Get, "/v2/skyblock/bazaar", answer);
        await using var provider = CreateProvider();

        // Counted in the file itself: a key that configuration reads differently would silently lose an item.
        using var list = JsonDocument.Parse(await File.ReadAllTextAsync(ConfigurationFile(ItemListFile)));
        var listed = list.RootElement.GetProperty("CatalogueImport").GetProperty("HypixelSkyBlock").GetProperty("Items").EnumerateObject().Count();
        await RunAsync(provider, "MarketplaceConfigurationSyncJob");
        await RunAsync(provider, "HypixelSkyBlockCatalogueImportJob");
        Assert.Equal(listed, await ReadAsync("SELECT COUNT(*) FROM items WHERE game_identifier = (SELECT identifier FROM games WHERE slug = 'hypixel-skyblock')"));

        var poll = await RunAsync(provider, JobScheduleReader.ConnectorPollingJobNamePrefix + "HypixelSkyBlock");
        Assert.Contains("matched=2 unmatched=0 invalid=0 changed=2 rejected=0 unconvertible=0", poll.Summary, StringComparison.Ordinal);
        await RunAsync(provider, "ReferencePriceJob");
        Assert.Equal(1464.1m, await ReadAsync("SELECT facts.price" + OfGame + "'Enchanted Diamond'"));
        Assert.Equal(28.9m, await ReadAsync("SELECT facts.price" + OfGame + "'Birch Log'"));
    }

    private static string ConfigurationFile(string name) => Path.Combine(AppContext.BaseDirectory, "Configuration", name);

    private ServiceProvider CreateProvider()
    {
        var builder = new ConfigurationBuilder();
        foreach (var name in new[]
        {
            "Ingestion.Shared.json", "Ingestion.HypixelSkyBlock.json", ItemListFile, "Worker.MarketplaceConfigurationSyncJob.json", "Worker.ConnectorPollingJob.json",
            "Worker.ReferencePriceJob.json", "Worker.HypixelSkyBlockCatalogueImportJob.json",
        })
        {
            builder.AddJsonFile(ConfigurationFile(name), optional: false);
        }

        var configuration = builder
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:VirtualEconomyIndex"] = fixture.ConnectionString })
            .Build();
        return fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<IConfiguration>(configuration);
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IHostApplicationLifetime, UnusedLifetime>();
            services.AddCacheInvalidationEventWriter();
            services.AddMarketplaceConfigurationSyncJob(configuration);
            services.AddHypixelSkyBlockConnector(configuration);
            services.AddHttpClient("HypixelSkyBlock").ConfigurePrimaryHttpMessageHandler(() => handler);
            services.AddPriceObservationWriter(configuration);
            services.AddMarketplaceListingSummaryWriter(configuration);
            services.AddObservationChangeWriter(configuration);
            services.AddVariantMatching(configuration);
            services.AddConnectorHealthRecorder(configuration);
            services.AddConnectorPollingJob(configuration);
            services.AddReferencePriceJob(configuration);
            services.AddHypixelSkyBlockCatalogueImportJob(configuration);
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
