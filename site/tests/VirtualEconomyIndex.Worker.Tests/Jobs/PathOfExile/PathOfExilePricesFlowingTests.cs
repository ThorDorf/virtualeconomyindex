using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;
using VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.ConfiguredItems;
using VirtualEconomyIndex.Worker.Jobs.MarketplaceConfigurationSyncJob;
using VirtualEconomyIndex.Worker.Jobs.PathOfExileCatalogueImportJob;
using VirtualEconomyIndex.Worker.Jobs.PathOfExileHistoryImportJob;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.PathOfExile;

/// <summary>
/// Path of Exile from the item list to the reference price, the backcast history and the index basket, through the real connector
/// and the shipped configuration, with hand-written responses. Prices must arrive in Chaos Orbs, unconverted (URL-3).
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class PathOfExilePricesFlowingTests(DatabaseFixture fixture) : IAsyncLifetime, IDisposable
{
    private const string League = "First League";
    private const string AddressesStatement = "SELECT GROUP_CONCAT(slug ORDER BY slug) FROM items WHERE game_identifier = (SELECT identifier FROM games WHERE slug = 'poe')";
    private const string OfGame = " JOIN item_variants AS variant ON variant.identifier = facts.variant_identifier JOIN games AS game ON game.identifier = variant.game_identifier AND game.slug = 'poe' ";
    private const string HalfAnHourLater = "UPDATE price_observations AS facts" + OfGame + "SET facts.observed_at_utc = facts.observed_at_utc - INTERVAL 30 MINUTE; SELECT ROW_COUNT()";

    private static readonly DateTime NowUtc = DatabaseFixture.SampleNowUtc;

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(NowUtc));
    private readonly string folder = Directory.CreateTempSubdirectory("poe-").FullName;
    private readonly RecordedResponseHandler handler = new();

    public void Dispose() => handler.Dispose();

    public Task InitializeAsync() => fixture.ResetAsync();

    public async Task DisposeAsync()
    {
        Directory.Delete(folder, recursive: true);
        await fixture.ResetAsync();
    }

    [Fact]
    public async Task PricesHistoryAndIndexArriveInTheCurrencyOfTheGameAndANewLeagueKeepsEveryAddress()
    {
        AnswerHour(NowUtc.AddHours(-1), League, divineOrbs: 100, vaalOrbs: 4000);
        AnswerHour(NowUtc.Date.AddDays(-3).AddHours(19), League, divineOrbs: 200, vaalOrbs: 2000);
        AnswerHour(NowUtc.Date.AddDays(-2).AddHours(19), League, divineOrbs: 125, vaalOrbs: 2000);
        AnswerHour(NowUtc.Date.AddDays(-1).AddHours(19), League, divineOrbs: 100, vaalOrbs: 4000);
        await using var provider = CreateProvider(League, NowUtc.Date.AddDays(-3));

        await RunAsync(provider, "MarketplaceConfigurationSyncJob");
        Assert.Contains("3 added", (await RunAsync(provider, "PathOfExileCatalogueImportJob")).Summary, StringComparison.Ordinal);
        Assert.Contains("0 added, 0 changed", (await RunAsync(provider, "PathOfExileCatalogueImportJob")).Summary, StringComparison.Ordinal);
        var addresses = await ReadTextAsync(AddressesStatement);
        Assert.Equal("divine-orb,vaal-orb,vaal-orb-2", addresses);

        var poll = await RunAsync(provider, JobScheduleReader.ConnectorPollingJobNamePrefix + "PathOfExile");
        Assert.Contains("matched=2 unmatched=0 invalid=0 changed=2 rejected=0 unconvertible=0", poll.Summary, StringComparison.Ordinal);
        await RunAsync(provider, "ReferencePriceJob");
        Assert.Equal(200m, await ReadAsync("SELECT MAX(facts.price) FROM reference_prices AS facts" + OfGame));
        Assert.Equal(0.5m, await ReadAsync("SELECT MIN(facts.price) FROM reference_prices AS facts" + OfGame));

        // Every day from the first of the league to yesterday, once.
        Assert.StartsWith("3 days, 6 prices", (await RunAsync(provider, "PathOfExileHistoryImportJob")).Summary, StringComparison.Ordinal);
        Assert.StartsWith("0 days", (await RunAsync(provider, "PathOfExileHistoryImportJob")).Summary, StringComparison.Ordinal);
        Assert.Equal(160m, await ReadAsync($"SELECT facts.price_amount FROM source_price_daily AS facts{OfGame}WHERE facts.price_date = '{NowUtc.Date.AddDays(-2):yyyy-MM-dd}' AND facts.price_amount > 1"));

        // Our own closes of today, as the daily rollup writes them, get the imported past in front of them.
        await ReadAsync("INSERT INTO reference_price_daily (variant_identifier, price_date, open_price, high_price, low_price, close_price, marketplace_count, total_quantity, listed_value, history_basis) "
            + string.Create(CultureInfo.InvariantCulture, $"SELECT facts.variant_identifier, '{NowUtc:yyyy-MM-dd}', facts.price, facts.price, facts.price, facts.price, 1, 1, 0, 'Archive' FROM reference_prices AS facts")
            + OfGame + "WHERE facts.price > 0; SELECT ROW_COUNT()");
        Assert.StartsWith("2 variants, 6 backcast days written, 0 prices without", (await RunAsync(provider, "HistoryBackcastJob")).Summary, StringComparison.Ordinal);

        // The basket of the index is complete only when each of its items has a price.
        await using (var scope = provider.CreateAsyncScope())
        {
            var definition = IndexDefinitionOptions.Read(provider.GetRequiredService<IConfiguration>(), "poe-test")!;
            var rule = scope.ServiceProvider.GetServices<IIndexSelectionRule>().Single(candidate => candidate.SelectionRuleName == definition.SelectionRule);
            Assert.Equal([1m, 1m], (await rule.SelectAsync(definition, 1, DateOnly.FromDateTime(NowUtc), CancellationToken.None)).Select(candidate => candidate.WeightingValue));
            Assert.Empty(await rule.SelectAsync(definition, 1, DateOnly.FromDateTime(NowUtc).AddDays(-30), CancellationToken.None));
        }

        // A new league: other prices, the same items at the same addresses.
        await ReadAsync(HalfAnHourLater);
        AnswerHour(NowUtc.AddHours(-1), "Next League", divineOrbs: 20, vaalOrbs: 30000);
        await using var nextLeague = CreateProvider("Next League", NowUtc.Date);
        Assert.Contains("0 added, 0 changed", (await RunAsync(nextLeague, "PathOfExileCatalogueImportJob")).Summary, StringComparison.Ordinal);
        await RunAsync(nextLeague, JobScheduleReader.ConnectorPollingJobNamePrefix + "PathOfExile");

        // Five times the last price waits for a second reading half an hour later; a small price keeps four decimals.
        await RunAsync(nextLeague, "ReferencePriceJob");
        Assert.Equal(200m, await ReadAsync("SELECT MAX(facts.price) FROM reference_prices AS facts" + OfGame));
        await ReadAsync(HalfAnHourLater);
        await RunAsync(nextLeague, "ReferencePriceJob");
        Assert.Equal(1000m, await ReadAsync("SELECT MAX(facts.price) FROM reference_prices AS facts" + OfGame));
        Assert.Equal(0.0667m, await ReadAsync("SELECT MIN(facts.price) FROM reference_prices AS facts" + OfGame));
        Assert.StartsWith("0 days", (await RunAsync(nextLeague, "PathOfExileHistoryImportJob")).Summary, StringComparison.Ordinal);
        Assert.Equal(addresses, await ReadTextAsync(AddressesStatement));
    }

    /// <summary>Both games run side by side: Path of Exile 2 gets its own prices and history in Exalted Orbs, and those of Path of Exile stay as they are.</summary>
    [Fact]
    public async Task PathOfExile2HasItsOwnCatalogueAndPricesBesideTheFirstGame()
    {
        const string OfSecondGame = " JOIN item_variants AS variant ON variant.identifier = facts.variant_identifier JOIN games AS game ON game.identifier = variant.game_identifier AND game.slug = 'poe2' ";
        AnswerHour(NowUtc.AddHours(-1), League, divineOrbs: 100, vaalOrbs: 4000);
        AnswerHour(NowUtc.Date.AddDays(-1).AddHours(19), League, divineOrbs: 100, vaalOrbs: 4000);
        AnswerHour(NowUtc.AddHours(-1), League, divineOrbs: 50, vaalOrbs: 8000, "poe2/", "CurrencyAddModToRare");
        AnswerHour(NowUtc.Date.AddDays(-1).AddHours(19), League, divineOrbs: 80, vaalOrbs: 8000, "poe2/", "CurrencyAddModToRare");
        await using var provider = CreateProvider(League, NowUtc.Date.AddDays(-1));

        await RunAsync(provider, "MarketplaceConfigurationSyncJob");
        foreach (var game in new[] { "PathOfExile", "PathOfExile2" })
        {
            await RunAsync(provider, game + "CatalogueImportJob");
            await RunAsync(provider, JobScheduleReader.ConnectorPollingJobNamePrefix + game);
            Assert.StartsWith("1 days, 2 prices", (await RunAsync(provider, game + "HistoryImportJob")).Summary, StringComparison.Ordinal);
        }

        await RunAsync(provider, "ReferencePriceJob");

        Assert.Equal(200m, await ReadAsync("SELECT MAX(facts.price) FROM reference_prices AS facts" + OfGame));
        Assert.Equal(400m, await ReadAsync("SELECT MAX(facts.price) FROM reference_prices AS facts" + OfSecondGame));
        Assert.Equal(0.25m, await ReadAsync("SELECT MIN(facts.price) FROM reference_prices AS facts" + OfSecondGame));
        Assert.Equal(250m, await ReadAsync("SELECT MAX(facts.price_amount) FROM source_price_daily AS facts" + OfSecondGame + "WHERE facts.source_name = 'PathOfExile2'"));
    }

    /// <summary>One hour in which 20,000 of the reference currency bought the Divine Orbs and 2,000 the Vaal Orbs.</summary>
    private void AnswerHour(DateTime hour, string league, int divineOrbs, int vaalOrbs, string realm = "", string reference = "CurrencyRerollRare")
    {
        var start = new DateTimeOffset(hour).ToUnixTimeSeconds();
        Answer(string.Create(CultureInfo.InvariantCulture, $"/api/currency-exchange/{realm}{start}"), string.Create(CultureInfo.InvariantCulture, $$$"""
            {"next_change_id":{{{start + 3600}}},"markets":[
             {"league":"{{{league}}}","market_pair":["Metadata/Items/Currency/{{{reference}}}","Metadata/Items/Currency/CurrencyModValues"],
              "volume_traded":{"Metadata/Items/Currency/{{{reference}}}":20000,"Metadata/Items/Currency/CurrencyModValues":{{{divineOrbs}}}}},
             {"league":"{{{league}}}","market_pair":["Metadata/Items/Currency/CurrencyCorrupt","Metadata/Items/Currency/{{{reference}}}"],
              "volume_traded":{"Metadata/Items/Currency/CurrencyCorrupt":{{{vaalOrbs}}},"Metadata/Items/Currency/{{{reference}}}":2000}}]}
            """));
    }

    private void Answer(string path, string body)
    {
        var file = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(file, body);
        handler.Map(HttpMethod.Get, path, file);
    }

    private ServiceProvider CreateProvider(string league, DateTime leagueStartsOn)
    {
        var builder = new ConfigurationBuilder();
        foreach (var name in new[]
        {
            "Ingestion.Shared", "Ingestion.PathOfExile", "Ingestion.PathOfExile2", "Worker.MarketplaceConfigurationSyncJob", "Worker.ConnectorPollingJob", "Worker.ReferencePriceJob",
            "Worker.HistoryBackcastJob", "Worker.PathOfExileCatalogueImportJob", "Worker.PathOfExileHistoryImportJob",
            "Worker.PathOfExile2CatalogueImportJob", "Worker.PathOfExile2HistoryImportJob",
        })
        {
            builder.AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", name + ".json"), optional: false);
        }

        var configuration = builder
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:VirtualEconomyIndex"] = fixture.ConnectionString,
                ["HistoryBackcast:MinimumPriceDays"] = "1",
                ["Indexes:Definitions:poe-test:GameSlug"] = "poe",
                ["Indexes:Definitions:poe-test:Name"] = "Test index",
                ["Indexes:Definitions:poe-test:ConstituentCount"] = "2",
                ["Indexes:Definitions:poe-test:Weighting"] = "Equal",
                ["Indexes:Definitions:poe-test:RebalanceDayOfMonth"] = "1",
                ["Indexes:Definitions:poe-test:BaseValue"] = "1000",
                ["Indexes:Definitions:poe-test:SelectionRule"] = "ConfiguredItems",
                ["Indexes:Definitions:poe-test:Rule:Items:0"] = "Currency/CurrencyModValues",
                ["Indexes:Definitions:poe-test:Rule:Items:1"] = "Currency/CurrencyCorrupt",
                ["Connectors:PathOfExile:League"] = league,
                ["Connectors:PathOfExile:LeagueStartsOn"] = leagueStartsOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["Connectors:PathOfExile:WindowHours"] = "1",
                ["Connectors:PathOfExile:RateLimit:TokenLimit"] = "1000",
                ["Connectors:PathOfExile2:Enabled"] = "true",
                ["Connectors:PathOfExile2:DisplayEnabled"] = "true",
                ["Connectors:PathOfExile2:League"] = league,
                ["Connectors:PathOfExile2:LeagueStartsOn"] = leagueStartsOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["Connectors:PathOfExile2:WindowHours"] = "1",
                ["CatalogueImport:PathOfExile2:Items:Currency/CurrencyModValues:Name"] = "Divine Orb",
                ["CatalogueImport:PathOfExile2:Items:Currency/CurrencyModValues:Category"] = "Currency",
                ["CatalogueImport:PathOfExile2:Items:Currency/CurrencyCorrupt:Name"] = "Vaal Orb",
                ["CatalogueImport:PathOfExile2:Items:Currency/CurrencyCorrupt:Category"] = "Currency",
                ["CatalogueImport:PathOfExile:BatchSize"] = "2",
                ["CatalogueImport:PathOfExile:Items:Currency/CurrencyModValues:Name"] = "Divine Orb",
                ["CatalogueImport:PathOfExile:Items:Currency/CurrencyModValues:Category"] = "Currency",
                ["CatalogueImport:PathOfExile:Items:Currency/CurrencyCorrupt:Name"] = "Vaal Orb",
                ["CatalogueImport:PathOfExile:Items:Currency/CurrencyCorrupt:Category"] = "Currency",
                ["CatalogueImport:PathOfExile:Items:Currency/Other:Name"] = "Vaal Orb",
                ["CatalogueImport:PathOfExile:Items:Currency/Other:Category"] = "Currency",
            })
            .Build();
        return fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<IConfiguration>(configuration);
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IHostApplicationLifetime, UnusedLifetime>();
            services.AddCacheInvalidationEventWriter();
            services.AddMarketplaceConfigurationSyncJob(configuration);
            services.AddPathOfExileConnector(configuration);
            services.AddPathOfExile2Connector(configuration);
            services.AddHttpClient("PathOfExile").ConfigurePrimaryHttpMessageHandler(() => handler);
            services.AddHttpClient("PathOfExile2").ConfigurePrimaryHttpMessageHandler(() => handler);
            services.AddPriceObservationWriter(configuration);
            services.AddMarketplaceListingSummaryWriter(configuration);
            services.AddObservationChangeWriter(configuration);
            services.AddVariantMatching(configuration);
            services.AddConnectorHealthRecorder(configuration);
            services.AddConnectorPollingJob(configuration);
            services.AddReferencePriceJob(configuration);
            services.AddPathOfExileCatalogueImportJob(configuration);
            services.AddPathOfExile2CatalogueImportJob(configuration);
            services.AddPathOfExileHistoryImportJob(configuration);
            services.AddPathOfExile2HistoryImportJob(configuration);
            services.AddHistoryBackcastJob(configuration);
            new ConfiguredItemsModule().Register(services, configuration, null!);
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

    private async Task<string> ReadTextAsync(string statement)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
#pragma warning disable CA2100 // The statements are constants of this class.
        await using var command = new MySqlCommand(statement, connection);
#pragma warning restore CA2100
        return (string)(await command.ExecuteScalarAsync())!;
    }

    private sealed class UnusedLifetime : IHostApplicationLifetime
    {
        public CancellationToken ApplicationStarted => CancellationToken.None;

        public CancellationToken ApplicationStopping => CancellationToken.None;

        public CancellationToken ApplicationStopped => CancellationToken.None;

        public void StopApplication() => throw new InvalidOperationException("A job asked to stop the application.");
    }
}
