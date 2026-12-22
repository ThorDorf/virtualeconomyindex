using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Ingestion.Connectors.AlbionOnlineData;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;
using VirtualEconomyIndex.Worker.Jobs.AlbionOnline;
using VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.TradedValue;
using VirtualEconomyIndex.Worker.Jobs.MarketplaceConfigurationSyncJob;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.AlbionOnline;

/// <summary>
/// Albion Online from the item list to the reference price, the history and the index, through the real connectors
/// and the shipped configuration, with hand-written responses. The prices must arrive in silver, unconverted (URL-3).
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class AlbionOnlinePricesFlowingTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string OfGame = " JOIN item_variants AS variant ON variant.identifier = facts.variant_identifier JOIN games AS game ON game.identifier = variant.game_identifier AND game.slug = 'albion' ";

    private static readonly DateTime NowUtc = DatabaseFixture.SampleNowUtc;

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(NowUtc));

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task PricesOfTheCitiesHistoryAndIndexArriveInSilver()
    {
        await using var provider = CreateProvider();

        await RunAsync(provider, "MarketplaceConfigurationSyncJob");
        var catalogue = await RunAsync(provider, "AlbionOnlineCatalogueImportJob");
        Assert.Contains("3 added", catalogue.Summary, StringComparison.Ordinal);
        Assert.Equal(1m, await ReadAsync("SELECT COUNT(*) FROM items AS item JOIN item_variants AS variant ON variant.identifier = item.default_variant_identifier JOIN games AS game ON game.identifier = item.game_identifier AND game.slug = 'albion' WHERE item.slug = 'adepts-bag' AND variant.label = 'Tier 4.0'"));

        Assert.Equal(1m, await ReadAsync("SELECT COUNT(*) FROM item_variants WHERE label = 'Tier 8.1'"));
        Assert.Equal(1m, await ReadAsync("SELECT COUNT(*) FROM item_variants AS variant JOIN items AS item ON item.identifier = variant.item_identifier WHERE variant.label = 'Standard' AND item.slug = 'iron-ore'"));

        await RunAsync(provider, JobScheduleReader.ConnectorPollingJobNamePrefix + "AlbionCaerleon");
        await RunAsync(provider, JobScheduleReader.ConnectorPollingJobNamePrefix + "AlbionLymhurst");
        var poll = await RunAsync(provider, JobScheduleReader.ConnectorPollingJobNamePrefix + "AlbionMartlock");
        Assert.Contains("matched=1 unmatched=0 invalid=0 changed=1 rejected=0 unconvertible=0", poll.Summary, StringComparison.Ordinal);
        Assert.Equal(3m, await ReadAsync($"SELECT COUNT(*) FROM marketplace_listing_summaries AS facts {OfGame} WHERE facts.reported_at_utc = '{Format(NowUtc.AddHours(-5))}'"));

        await RunAsync(provider, "ReferencePriceJob");
        Assert.Equal(7000m, await ReadAsync("SELECT MIN(facts.price) FROM reference_prices AS facts" + OfGame));

        await RunAsync(provider, "AlbionOnlineHistoryImportJob");
        Assert.Equal(6500m, await ReadAsync("SELECT MIN(facts.price_amount) FROM source_price_daily AS facts" + OfGame));

        // The next day the last days are read again, because some trades are reported later.
        clock.Advance(TimeSpan.FromDays(1));
        await RunAsync(provider, "AlbionOnlineHistoryImportJob", NowUtc.AddDays(1));
        Assert.Equal(1m, await ReadAsync("SELECT COUNT(*) FROM source_price_daily AS facts" + OfGame + "WHERE facts.source_name = 'AlbionOnlineLaterTrades'"));

        await ReadAsync("INSERT INTO reference_price_daily (variant_identifier, price_date, open_price, high_price, low_price, close_price, marketplace_count, total_quantity, listed_value, history_basis) "
            + string.Create(CultureInfo.InvariantCulture, $"SELECT facts.variant_identifier, '{NowUtc:yyyy-MM-dd}', facts.price, facts.price, facts.price, facts.price, 1, 0, 0, 'Archive' FROM reference_prices AS facts")
            + OfGame + "WHERE facts.price > 0; SELECT ROW_COUNT()");
        Assert.StartsWith("1 variants, 1 backcast days written", (await RunAsync(provider, "HistoryBackcastJob")).Summary, StringComparison.Ordinal);

        await using var scope = provider.CreateAsyncScope();
        var definition = IndexDefinitionOptions.Read(provider.GetRequiredService<IConfiguration>(), "albion-100")!;
        definition.ConstituentCount = 1;
        var rule = scope.ServiceProvider.GetServices<IIndexSelectionRule>().Single(candidate => candidate.SelectionRuleName == definition.SelectionRule);
        Assert.Single(await rule.SelectAsync(definition, 1, DateOnly.FromDateTime(NowUtc), CancellationToken.None));
    }

    private static string Format(DateTime time) => time.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);

    private ServiceProvider CreateProvider()
    {
        var builder = new ConfigurationBuilder();
        foreach (var name in new[]
        {
            "Ingestion.Shared", "Ingestion.AlbionOnlineData", "Worker.MarketplaceConfigurationSyncJob", "Worker.ConnectorPollingJob", "Worker.ReferencePriceJob",
            "Worker.HistoryBackcastJob", "Worker.AlbionOnline",
        })
        {
            builder.AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", name + ".json"), optional: false);
        }

        var configuration = builder
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:VirtualEconomyIndex"] = fixture.ConnectionString,
                ["Connectors:AlbionCaerleon:RateLimit:TokenLimit"] = "1000",
                ["Connectors:AlbionCaerleon:RateLimit:TokensPerPeriod"] = "1000",
                ["Indexes:Definitions:albion-100:Rule:MinimumTradedDays"] = "1",
                ["Indexes:Definitions:albion-100:Rule:MinimumHistoryDays"] = "2",
            })
            .Build();
        return fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<IConfiguration>(configuration);
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IHostApplicationLifetime, UnusedLifetime>();
            services.AddCacheInvalidationEventWriter();
            services.AddMarketplaceConfigurationSyncJob(configuration);
            services.AddSingleton(new AlbionOnlineItemList { Items = [new("T4_BAG", "Adept's Bag", "Bags", 4, [0, 1]), new("T4_ORE", "Iron Ore", "Resources", 4, [0]), new("T8_2H_AXE_AVALON", "Elder's Realmbreaker", "Axes", 8, [1])] });
            services.AddAlbionOnlineDataConnectors(configuration);
            services.AddHttpClient("AlbionCaerleon").ConfigurePrimaryHttpMessageHandler(() => new BagHandler());
            services.AddPriceObservationWriter(configuration);
            services.AddMarketplaceListingSummaryWriter(configuration);
            services.AddObservationChangeWriter(configuration);
            services.AddVariantMatching(configuration);
            services.AddConnectorHealthRecorder(configuration);
            services.AddConnectorPollingJob(configuration);
            services.AddReferencePriceJob(configuration);
            services.AddAlbionOnlineJobs(configuration);
            services.AddHistoryBackcastJob(configuration);
            new TradedValueModule().Register(services, configuration, null!);
        });
    }

    private static async Task<JobStepResult> RunAsync(ServiceProvider provider, string jobName, DateTime? atUtc = null)
    {
        var nowUtc = atUtc ?? NowUtc;
        string? savedState = null;
        for (var step = 1; step <= 100; step++)
        {
            await using var scope = provider.CreateAsyncScope();
            var job = scope.ServiceProvider.GetServices<IBackgroundJob>()
                .Concat(scope.ServiceProvider.GetServices<IBackgroundJobSource>().SelectMany(source => source.CreateJobs()))
                .Single(candidate => candidate.Name == jobName);
            var result = await job.RunStepAsync(new JobStepContext(step, nowUtc, nowUtc.AddSeconds(200), nowUtc, null, savedState), CancellationToken.None);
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

    /// <summary>Knows one item, the bag of tier 4, in three cities.</summary>
    private sealed class BagHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            var body = !path.Split('/')[^1].Replace(".json", string.Empty, StringComparison.Ordinal).Split(',').Contains("T4_BAG") ? "[]"
                : path.Contains("/prices/", StringComparison.Ordinal) ? $"[{Offer("Caerleon", 7300)},{Offer("Lymhurst", 7000)},{Offer("Martlock", 6400)}]"
                : $$"""[{"location":"Caerleon","item_id":"T4_BAG","quality":1,"data":[{"item_count":10,"avg_price":6500,"timestamp":"{{Format(NowUtc.Date.AddDays(-1))}}"}]}]""";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }

        private static string Offer(string city, int price) => string.Create(
            CultureInfo.InvariantCulture,
            $$"""{"item_id":"T4_BAG","city":"{{city}}","quality":1,"sell_price_min":{{price}},"sell_price_min_date":"{{Format(NowUtc.AddHours(-5))}}","buy_price_max":0,"buy_price_max_date":"0001-01-01T00:00:00"}""");
    }
}
