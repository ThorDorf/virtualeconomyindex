using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Ingestion.Connectors.GuildWars2;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;
using VirtualEconomyIndex.Worker.Jobs.GuildWars2;
using VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.TradedValue;
using VirtualEconomyIndex.Worker.Jobs.MarketplaceConfigurationSyncJob;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.GuildWars2;

/// <summary>
/// Guild Wars 2 from the item list to the reference price and the backcast history, through the real connector and
/// the shipped configuration, with hand-written responses. The game's prices must arrive in copper, unconverted (URL-3).
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class GuildWars2PricesFlowingTests(DatabaseFixture fixture) : IAsyncLifetime, IDisposable
{
    private const string OfGame = " JOIN item_variants AS variant ON variant.identifier = facts.variant_identifier JOIN games AS game ON game.identifier = variant.game_identifier AND game.slug = 'gw2' ";

    private static readonly DateTime NowUtc = DatabaseFixture.SampleNowUtc;

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(NowUtc));
    private readonly string folder = Directory.CreateTempSubdirectory("gw2-").FullName;
    private readonly RecordedResponseHandler handler = new();

    public void Dispose() => handler.Dispose();

    public Task InitializeAsync() => fixture.ResetAsync();

    public async Task DisposeAsync()
    {
        Directory.Delete(folder, recursive: true);
        await fixture.ResetAsync();
    }

    [Fact]
    public async Task PricesHistoryAndCatalogueArriveInCopper()
    {
        var yesterday = NowUtc.Date.AddDays(-1);
        Answer("/gw2/v1/items/json?fields=id,1d_sell_sold,7d_sell_value&filter=marketable:TRUE&beautify=min", """
            [{"id":19721,"1d_sell_sold":436678,"7d_sell_value":7644924384},{"id":30689,"1d_sell_sold":1,"7d_sell_value":214259991},
             {"id":19976,"1d_sell_sold":30350,"7d_sell_value":2424341996},{"id":24,"1d_sell_sold":5,"7d_sell_value":3},{"id":25}]
            """);
        Answer("/v2/items?ids=19721,19976,30689&lang=en", """
            [{"id":19721,"name":"Glob of Ectoplasm","type":"Trophy","rarity":"Exotic","level":0,"vendor_value":256},
             {"id":19976,"name":"Mystic Coin","type":"Trophy","rarity":"Rare","level":0,"vendor_value":50},
             {"id":30689,"name":"Eternity","type":"Weapon","rarity":"Legendary","level":80,"vendor_value":100000}]
            """);
        Answer("/v2/commerce/prices?ids=19721,19976,30689", """
            [{"id":19721,"buys":{"quantity":547658,"unit_price":1833},"sells":{"quantity":2255713,"unit_price":1998}},
             {"id":19976,"buys":{"quantity":5,"unit_price":20000},"sells":{"quantity":5,"unit_price":20999}},
             {"id":30689,"buys":{"quantity":41102,"unit_price":26000000},"sells":{"quantity":38,"unit_price":32009988}}]
            """);
        Answer("/gw2/v2/history/json?itemID=19721,19976,30689&start=" + yesterday.AddDays(-365).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), string.Create(CultureInfo.InvariantCulture, $$"""
            [{"date":"{{yesterday:yyyy-MM-dd}}T00:00:00Z","itemID":19721,"sell_price_avg":1982,"sell_sold":300000},
             {"date":"{{yesterday.AddDays(-1):yyyy-MM-dd}}T00:00:00Z","itemID":19721,"sell_price_avg":1979,"sell_sold":300000},
             {"date":"{{yesterday:yyyy-MM-dd}}T00:00:00Z","itemID":30689,"sell_price_avg":31997137,"sell_sold":1},
             {"date":"{{NowUtc:yyyy-MM-dd}}T00:00:00Z","itemID":30689,"sell_price_avg":1,"sell_sold":1}]
            """));
        await using var provider = CreateProvider();

        await RunAsync(provider, "MarketplaceConfigurationSyncJob");
        Assert.Contains("3 added", (await RunAsync(provider, "GuildWars2CatalogueImportJob")).Summary, StringComparison.Ordinal);
        Assert.Equal(2m, await ReadAsync("SELECT item_count FROM item_categories WHERE slug = 'trophies-and-rare-materials'"));

        var poll = await RunAsync(provider, JobScheduleReader.ConnectorPollingJobNamePrefix + "GuildWars2");
        Assert.Contains("matched=3 unmatched=0 invalid=0 changed=3 rejected=0 unconvertible=0", poll.Summary, StringComparison.Ordinal);
        await RunAsync(provider, "ReferencePriceJob");
        Assert.Equal(32009988m, await ReadAsync("SELECT MAX(facts.price) FROM reference_prices AS facts" + OfGame));
        Assert.Equal(1998m, await ReadAsync("SELECT MIN(facts.price) FROM reference_prices AS facts" + OfGame));

        await RunAsync(provider, "GuildWars2HistoryImportJob");
        Assert.Equal(3m, await ReadAsync("SELECT COUNT(*) FROM source_price_daily AS facts" + OfGame + "WHERE facts.source_name = 'DataWars2' AND facts.currency_code = 'XXX'"));

        // Our own closes of today, as the daily rollup writes them. The past stays as the exchange had it, unscaled: 1982.
        await ReadAsync("INSERT INTO reference_price_daily (variant_identifier, price_date, open_price, high_price, low_price, close_price, marketplace_count, total_quantity, listed_value, history_basis) "
            + string.Create(CultureInfo.InvariantCulture, $"SELECT facts.variant_identifier, '{NowUtc:yyyy-MM-dd}', facts.price, facts.price, facts.price, facts.price, 1, 1, 0, 'Archive' FROM reference_prices AS facts")
            + OfGame + "WHERE facts.price > 0; SELECT ROW_COUNT()");
        await RunAsync(provider, "HistoryBackcastJob");
        Assert.Equal(3m, await ReadAsync("SELECT COUNT(*) FROM reference_price_daily AS facts" + OfGame + "WHERE facts.history_basis = 'Backcast'"));
        Assert.Equal(1982m, await ReadAsync("SELECT MIN(facts.close_price) FROM reference_price_daily AS facts" + OfGame + "WHERE facts.price_date = '" + yesterday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "'"));

        await using var scope = provider.CreateAsyncScope();
        var definition = IndexDefinitionOptions.Read(provider.GetRequiredService<IConfiguration>(), "gw2-100")!;
        definition.ConstituentCount = 2;
        var rule = scope.ServiceProvider.GetServices<IIndexSelectionRule>().Single(candidate => candidate.SelectionRuleName == definition.SelectionRule);
        var selected = await rule.SelectAsync(definition, 1, DateOnly.FromDateTime(NowUtc), CancellationToken.None);
        Assert.Equal([39610000m, 1066571.2333m], selected.Select(candidate => Math.Round(candidate.WeightingValue, 4)));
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
            "Ingestion.Shared", "Ingestion.GuildWars2", "Worker.MarketplaceConfigurationSyncJob", "Worker.ConnectorPollingJob", "Worker.ReferencePriceJob",
            "Worker.HistoryBackcastJob", "Worker.GuildWars2", "Worker.IndexGw2100",
        })
        {
            builder.AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", name + ".json"), optional: false);
        }

        var configuration = builder
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:VirtualEconomyIndex"] = fixture.ConnectionString,
                ["HistoryBackcast:MinimumPriceDays"] = "1",
                ["CatalogueImport:GuildWars2:MinimumItems"] = "3",
                ["CatalogueImport:GuildWars2:MaximumItems"] = "3",
                ["CatalogueImport:GuildWars2:BatchSize"] = "2",
                ["Indexes:Definitions:gw2-100:Rule:MinimumTradedDays"] = "1",
                ["Indexes:Definitions:gw2-100:Rule:MinimumHistoryDays"] = "2",
                ["Connectors:GuildWars2:RateLimit:TokenLimit"] = "1000",
                ["Connectors:DataWars2:RateLimit:TokenLimit"] = "1000",
            })
            .Build();
        return fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<IConfiguration>(configuration);
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IHostApplicationLifetime, UnusedLifetime>();
            services.AddCacheInvalidationEventWriter();
            services.AddMarketplaceConfigurationSyncJob(configuration);
            services.AddGuildWars2Connector(configuration);
            services.AddHttpClient("GuildWars2").ConfigurePrimaryHttpMessageHandler(() => handler);
            services.AddHttpClient("DataWars2").ConfigurePrimaryHttpMessageHandler(() => handler);
            services.AddPriceObservationWriter(configuration);
            services.AddMarketplaceListingSummaryWriter(configuration);
            services.AddObservationChangeWriter(configuration);
            services.AddVariantMatching(configuration);
            services.AddConnectorHealthRecorder(configuration);
            services.AddConnectorPollingJob(configuration);
            services.AddReferencePriceJob(configuration);
            services.AddHistoryBackcastJob(configuration);
            new GuildWars2JobsModule().Register(services, configuration, null!);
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
