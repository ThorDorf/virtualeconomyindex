using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Ingestion.History.Contract;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.DailySeriesImport;
using VirtualEconomyIndex.Worker.ExchangeCatalogue;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;
using VirtualEconomyIndex.Worker.Jobs.MarketplaceConfigurationSyncJob;
using VirtualEconomyIndex.Worker.Scheduling;
using VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Polling;

namespace VirtualEconomyIndex.Worker.Tests.ExchangeGames;

/// <summary>The parts every game with its own exchange shares: the catalogue writer, the daily series and the item list of a poll.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ExchangeGamePartsTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private static readonly DateTime NowUtc = DatabaseFixture.SampleNowUtc;
    private static readonly DateOnly Yesterday = DateOnly.FromDateTime(NowUtc).AddDays(-1);

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(NowUtc));
    private readonly ScriptedConnector connector = new("RuneScapeWiki", new ConnectorCapabilities(ReturnsCompleteSnapshot: false, RequiresItemList: true));

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Items_history_and_the_list_of_a_poll_follow_from_the_identifiers_of_the_exchange()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var writer = services.GetRequiredService<ExchangeCatalogueWriter>();
        var target = new ExchangeCatalogueTarget("osrs", "Item", ["grand-exchange"], ["Weapons", "Other items"], 2);
        ExchangeCatalogueItem[] items =
        [
            new("1", "Blade", "Weapons", """{"level":80,"kind":"Sword"}"""),
            new("2", "Arcane", "Other items", "{}", [new("Rank 0", "2:0"), new("Rank 5", "2:5")]),
            new("3", "Blade", "Weapons", "{}"),
        ];

        await services.GetServices<IBackgroundJob>().Single(job => job.Name == "MarketplaceConfigurationSyncJob").RunStepAsync(Step(null), CancellationToken.None);
        await writer.EnsureReadyAsync(target, CancellationToken.None);
        await Assert.ThrowsAsync<CatalogueImportException>(() => writer.EnsureReadyAsync(target with { MarketplaceSlugs = ["grand-exchange", "missing"] }, CancellationToken.None));
        Assert.Equal("3 items listed, 3 added, 0 changed.", (await writer.WriteAsync(target, items, Step(null), CancellationToken.None)).Summary);

        // The same facts in another order are no change; a moved item is.
        items[0] = new("1", "Blade", "Weapons", """{ "kind": "Sword", "level": 80 }""");
        Assert.Equal("3 items listed, 0 added, 0 changed.", (await writer.WriteAsync(target, items, Step(null), CancellationToken.None)).Summary);
        items[2] = new("3", "Blade", "Other items", "{}");
        Assert.Equal("3 items listed, 0 added, 1 changed.", (await writer.WriteAsync(target, items, Step(null), CancellationToken.None)).Summary);
        Assert.Equal("blade,arcane,blade-2", await ReadAsync("SELECT GROUP_CONCAT(slug ORDER BY source_key) FROM items WHERE source_key IN ('1', '2', '3')"));
        Assert.Equal("rank-0", await ReadAsync("SELECT variant.slug FROM items AS item JOIN item_variants AS variant ON variant.identifier = item.default_variant_identifier WHERE item.slug = 'arcane'"));
        Assert.Equal("2", await ReadAsync("SELECT item_count FROM item_categories WHERE slug = 'other-items'"));

        await CheckDailySeriesAsync(services.GetRequiredService<DailySeriesImporter>());
        await CheckPollAsync(services);
    }

    private async Task CheckDailySeriesAsync(DailySeriesImporter importer)
    {
        var options = new DailySeriesImportOptions
        {
            MarketplaceSlug = "grand-exchange",
            SourceName = "First",
            LaterDaysSourceName = "Later",
            MaximumDays = 30,
            ItemsPerRequest = 3,
            SecondsPerStep = 1,
        };
        var requests = new List<string>();
        Task<IReadOnlyDictionary<string, IReadOnlyList<SourceDailyPoint>>> Read(IReadOnlyList<string> identifiers, DateOnly firstDay, CancellationToken cancellationToken)
        {
            requests.Add(string.Create(CultureInfo.InvariantCulture, $"{string.Join(' ', identifiers)} from {firstDay:yyyy-MM-dd}"));
            if (identifiers.Contains("3"))
            {
                throw new HttpRequestException("Not today.");
            }

            // Today is not finished and may not be stored.
            var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
            return Task.FromResult<IReadOnlyDictionary<string, IReadOnlyList<SourceDailyPoint>>>(new Dictionary<string, IReadOnlyList<SourceDailyPoint>>
            {
                ["1"] = [new(today.AddDays(-1), "AverageSale", 0.0125m, "XXX", 7), new(today, "AverageSale", 9m, "XXX", 1)],
            });
        }

        var first = await importer.RunStepAsync(options, Read, Step(null), CancellationToken.None);
        Assert.Equal((3, 1), (first.ProcessedCount, first.FailedCount));
        Assert.Equal(["1 2:0 2:5 from " + Yesterday.AddDays(-29).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), "3 from " + Yesterday.AddDays(-29).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)], requests);
        Assert.Equal("First 0.0125 7", await ReadAsync("SELECT GROUP_CONCAT(source_name, ' ', price_amount, ' ', volume) FROM source_price_daily WHERE source_name IN ('First', 'Later')"));

        // The next day only the new day of the item with history is asked for, under the other name.
        clock.Advance(TimeSpan.FromDays(1));
        requests.Clear();
        options.ItemsPerRequest = 1;
        await importer.RunStepAsync(options, Read, Step(null), CancellationToken.None);
        Assert.Equal("1 from " + Yesterday.AddDays(1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), requests[0]);
        Assert.Equal("First,Later", await ReadAsync("SELECT GROUP_CONCAT(source_name ORDER BY price_date) FROM source_price_daily WHERE source_name IN ('First', 'Later')"));

        // An item that was last traded long ago does not make the source send all the days since.
        requests.Clear();
        options.MaximumLaterDays = 1;
        clock.Advance(TimeSpan.FromDays(5));
        await importer.RunStepAsync(options, Read, Step(null), CancellationToken.None);
        Assert.Equal("1 from " + Yesterday.AddDays(6).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), requests[0]);

        // The best-known items come first in a run, and a run that goes on does not read them again.
        requests.Clear();
        options.FirstItemIdentifiers = ["2:5", "unknown"];
        await importer.RunStepAsync(options, Read, Step(null), CancellationToken.None);
        Assert.StartsWith("2:5 from ", requests[0], StringComparison.Ordinal);
        requests.Clear();
        await importer.RunStepAsync(options, Read, Step("1"), CancellationToken.None);
        Assert.StartsWith("2:0 from ", requests[0], StringComparison.Ordinal);
    }

    private async Task CheckPollAsync(IServiceProvider services)
    {
        var job = services.GetRequiredService<ConnectorPollingJobSource>().CreateJobs().Single();
        await job.RunStepAsync(Step(null), CancellationToken.None);
        Assert.Equal(["1", "2:0", "2:5"], connector.LastContext!.RequestedExternalItemIdentifiers);
        Assert.Empty(connector.LastContext.RequestedMarketHashNames);
    }

    private JobStepContext Step(string? savedState)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return new JobStepContext(1, now, now.AddSeconds(200), now, null, savedState);
    }

    private ServiceProvider CreateProvider()
    {
        var builder = new ConfigurationBuilder();
        foreach (var name in new[] { "Ingestion.Shared", "Ingestion.RuneScapeWiki", "Worker.MarketplaceConfigurationSyncJob", "Worker.ConnectorPollingJob" })
        {
            builder.AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", name + ".json"), optional: false);
        }

        var configuration = builder
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:VirtualEconomyIndex"] = fixture.ConnectionString,
                ["Connectors:RuneScapeWiki:MaximumItemsPerCycle"] = "3",
                ["DailySeriesImport:Test:MarketplaceSlug"] = "grand-exchange",
            })
            .Build();
        return fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<IConfiguration>(configuration);
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IHostApplicationLifetime, UnusedLifetime>();
            services.AddExchangeCatalogueWriter();
            services.AddDailySeriesImport(configuration, "Test");
            services.AddMarketplaceConfigurationSyncJob(configuration);
            services.Configure<ConnectorOptions>(connector.ConnectorName, configuration.GetSection("Connectors:RuneScapeWiki"));
            services.AddSingleton<IMarketplaceConnector>(connector);
            services.AddPriceObservationWriter(configuration);
            services.AddMarketplaceListingSummaryWriter(configuration);
            services.AddObservationChangeWriter(configuration);
            services.AddVariantMatching(configuration);
            services.AddConnectorHealthRecorder(configuration);
            services.AddConnectorPollingJob(configuration);
        });
    }

    private async Task<string?> ReadAsync(string statement)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
#pragma warning disable CA2100 // The statements are constants of this class.
        await using var command = new MySqlCommand(statement, connection);
#pragma warning restore CA2100
        return Convert.ToString(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }

    private sealed class UnusedLifetime : IHostApplicationLifetime
    {
        public CancellationToken ApplicationStarted => CancellationToken.None;

        public CancellationToken ApplicationStopping => CancellationToken.None;

        public CancellationToken ApplicationStopped => CancellationToken.None;

        public void StopApplication() => throw new InvalidOperationException("A job asked to stop the application.");
    }
}
