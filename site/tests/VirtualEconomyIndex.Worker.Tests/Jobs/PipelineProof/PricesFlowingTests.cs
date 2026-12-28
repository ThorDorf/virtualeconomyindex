using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJobContainers;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;
using VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;
using VirtualEconomyIndex.Worker.Jobs.DataRetentionJob;
using VirtualEconomyIndex.Worker.Jobs.HourlyRollupJob;
using VirtualEconomyIndex.Worker.Jobs.MarketplaceConfigurationSyncJob;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;
using VirtualEconomyIndex.Worker.Scheduling;
using PollingJob = VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling.ConnectorPollingJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.PipelineProof;

/// <summary>
/// Task ING-028, <c>milestone:prices-flowing</c>: the whole phase 0 pipeline from catalogue to daily rollup with three
/// connectors, through the real job classes, on a database that holds reference data only. The three connectors are fakes
/// with complete configuration sections; nothing touches the network.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class PricesFlowingTests : IClassFixture<PricesFlowingTests.ResetOnDispose>, IAsyncLifetime
{
    private const int VariantCount = 12;
    private const int ConnectorCount = 3;
    private const string UnmatchedName = "Proof name the catalogue does not know";

    /// <summary>The tables <see cref="DatabaseFixture.ResetAsync"/> keeps: the reference data of the migrations.</summary>
    private static readonly string[] ReferenceTableNames =
        ["games", "item_classes", "currencies", "release_cohorts", "operational_flags", "__EFMigrationsHistory"];

    private static readonly string[] ConnectorNames = ["ProofAlpha", "ProofBeta", "ProofGamma"];

    private static readonly string[] WorkerFragmentNames =
    [
        "Worker.MarketplaceConfigurationSyncJob.json",
        "Worker.CatalogueImportJob.json",
        "Worker.ConnectorPollingJob.json",
        "Worker.HourlyRollupJob.json",
        "Worker.DailyRollupJob.json",
        "Worker.DataRetentionJob.json",
        "Worker.ReferencePriceJob.json",
        "Data.Queries.json",
    ];

    private static readonly DateTime FirstPollUtc = DatabaseFixture.SampleNowUtc;

    private readonly DatabaseFixture fixture;
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(FirstPollUtc));

    public PricesFlowingTests(DatabaseFixture fixture, ResetOnDispose resetOnDispose)
    {
        this.fixture = fixture;
        resetOnDispose.Fixture = fixture;
    }

    public Task InitializeAsync() => TruncateToReferenceDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task ThreeConnectorsCarryPricesFromTheCatalogueToTheDailyRollup()
    {
        var configuration = CreateConfiguration();
        var connectors = ConnectorNames.ToDictionary(name => name, name => new ProofConnector(name), StringComparer.Ordinal);
        for (var connectorIndex = 0; connectorIndex < ConnectorCount; connectorIndex++)
        {
            var connector = connectors[ConnectorNames[connectorIndex]];
            for (var variantIndex = 0; variantIndex < VariantCount; variantIndex++)
            {
                connector.Prices[ProofCatalogue.MarketHashNames[variantIndex]] = (10m + variantIndex + (connectorIndex * 0.5m), 1 + variantIndex);
            }
        }

        connectors["ProofAlpha"].UnmatchedNames.Add(UnmatchedName);
        var catalogueSource = new ProofCatalogueSource();
        await using var provider = CreateProvider(configuration, catalogueSource, connectors.Values);

        // 1. Marketplace rows from configuration.
        var sync = await RunToCompletionAsync(provider, "MarketplaceConfigurationSyncJob");
        Assert.Contains("Marketplaces: 3 inserted", sync.Summary, StringComparison.Ordinal);
        Assert.Equal(3, await CountAsync("SELECT COUNT(*) FROM marketplaces"));
        Assert.Equal(3, await CountAsync("SELECT COUNT(*) FROM marketplaces WHERE connector_name LIKE 'Proof%' AND is_enabled = 1"));

        // 2. The catalogue: 5 items, 12 variants, each with a slug.
        await RunToCompletionAsync(provider, "CatalogueImportJob");
        Assert.Equal(1, catalogueSource.CallCount);
        Assert.Equal(5, await CountAsync("SELECT COUNT(*) FROM items"));
        Assert.Equal(VariantCount, await CountAsync("SELECT COUNT(*) FROM item_variants"));
        Assert.Equal(VariantCount, await CountAsync("SELECT COUNT(*) FROM item_variants WHERE slug <> '' AND market_hash_name IS NOT NULL"));
        Assert.Equal(VariantCount, await CountAsync("SELECT COUNT(*) FROM slugs WHERE entity_type = 'ItemVariant'"));

        // 3. The first polls: every variant on every marketplace.
        await PollAllAsync(provider);
        Assert.Equal(36, await CountAsync("SELECT COUNT(*) FROM price_observations"));
        Assert.Equal(36, await CountAsync("SELECT COUNT(*) FROM marketplace_listing_summaries"));
        Assert.Equal(36, await CountAsync("SELECT COUNT(*) FROM marketplace_listing_summaries WHERE lowest_price IS NOT NULL"));

        // 4. Ten minutes later each connector changes one price and no longer lists one item.
        clock.Advance(TimeSpan.FromMinutes(10));
        var secondPollUtc = clock.GetUtcNow().UtcDateTime;
        for (var connectorIndex = 0; connectorIndex < ConnectorCount; connectorIndex++)
        {
            var connector = connectors[ConnectorNames[connectorIndex]];
            var changedName = ProofCatalogue.MarketHashNames[connectorIndex];
            connector.Prices[changedName] = (connector.Prices[changedName].Price + 1m, connector.Prices[changedName].Quantity);
            connector.Prices.Remove(ProofCatalogue.MarketHashNames[VariantCount - 1 - connectorIndex]);
        }

        await PollAllAsync(provider);
        Assert.Equal(42, await CountAsync("SELECT COUNT(*) FROM price_observations"));
        Assert.Equal(6, await CountAsync("SELECT COUNT(*) FROM price_observations WHERE observed_at_utc = @time", secondPollUtc));
        Assert.Equal(3, await CountAsync("SELECT COUNT(*) FROM price_observations WHERE observed_at_utc = @time AND price IS NOT NULL", secondPollUtc));
        Assert.Equal(3, await CountAsync("SELECT COUNT(*) FROM price_observations WHERE observed_at_utc = @time AND price IS NULL AND quantity = 0", secondPollUtc));
        Assert.Equal(36, await CountAsync("SELECT COUNT(*) FROM marketplace_listing_summaries"));
        Assert.Equal(3, await CountAsync("SELECT COUNT(*) FROM marketplace_listing_summaries WHERE lowest_price IS NULL AND quantity = 0"));

        // Connector health: three rows without failures; the one unknown name is counted.
        Assert.Equal(3, await CountAsync("SELECT COUNT(*) FROM connector_health"));
        Assert.Equal(3, await CountAsync("SELECT COUNT(*) FROM connector_health WHERE consecutive_failure_count = 0 AND last_success_at_utc = @time", secondPollUtc));
        Assert.Equal(1, await CountAsync("SELECT SUM(last_unmatched_count) FROM connector_health"));
        Assert.Equal(1, await CountAsync("SELECT last_unmatched_count FROM connector_health WHERE connector_name = 'ProofAlpha'"));

        // 5. Hourly and daily rollups: one row for every series.
        await RunToCompletionAsync(provider, "HourlyRollupJob");
        await RunToCompletionAsync(provider, "DailyRollupJob");
        Assert.Equal(36, await CountAsync("SELECT COUNT(*) FROM (SELECT DISTINCT variant_identifier, marketplace_identifier FROM price_observations) AS series"));
        Assert.Equal(36, await CountAsync("SELECT COUNT(*) FROM price_rollups_hourly WHERE bucket_start_utc = @time", FirstPollUtc));
        Assert.Equal(36, await CountAsync("SELECT COUNT(*) FROM price_rollups_daily WHERE bucket_date = DATE(@time)", FirstPollUtc));
        Assert.Equal(0, await CountAsync(
            "SELECT COUNT(*) FROM (SELECT DISTINCT variant_identifier, marketplace_identifier FROM price_observations) AS series "
            + "WHERE NOT EXISTS (SELECT 1 FROM price_rollups_hourly AS hourly WHERE hourly.variant_identifier = series.variant_identifier AND hourly.marketplace_identifier = series.marketplace_identifier) "
            + "OR NOT EXISTS (SELECT 1 FROM price_rollups_daily AS daily WHERE daily.variant_identifier = series.variant_identifier AND daily.marketplace_identifier = series.marketplace_identifier)"));
        Assert.Equal(6, await CountAsync("SELECT COUNT(*) FROM price_rollups_daily WHERE observation_count = 2"));
        Assert.Equal(3, await CountAsync("SELECT COUNT(*) FROM price_rollups_daily WHERE close_price IS NULL AND close_quantity = 0"));
        Assert.Equal(1, await CountAsync(
            "SELECT COUNT(*) FROM price_rollups_daily AS daily JOIN item_variants AS variant ON variant.identifier = daily.variant_identifier "
            + "JOIN marketplaces AS marketplace ON marketplace.identifier = daily.marketplace_identifier "
            + "WHERE marketplace.connector_name = 'ProofAlpha' AND variant.market_hash_name = @name AND daily.open_price = 10 AND daily.close_price = 11",
            ProofCatalogue.MarketHashNames[0]));

        // 6. Retention deletes nothing younger than Retention:RawObservationDays; an observation older than that goes.
        await InsertObservationAsync(clock.GetUtcNow().UtcDateTime.AddDays(-15));
        var retention = await RunToCompletionAsync(provider, "DataRetentionJob");
        Assert.Equal(0, retention.FailedCount);
        Assert.StartsWith("Deleted 1 rows", retention.Summary, StringComparison.Ordinal);
        Assert.Equal(42, await CountAsync("SELECT COUNT(*) FROM price_observations"));
        Assert.Equal(36, await CountAsync("SELECT COUNT(*) FROM marketplace_listing_summaries"));
        Assert.Equal(36, await CountAsync("SELECT COUNT(*) FROM price_rollups_hourly"));
        Assert.Equal(36, await CountAsync("SELECT COUNT(*) FROM price_rollups_daily"));
        Assert.Equal(3, await CountAsync("SELECT COUNT(*) FROM connector_health"));
    }

    /// <summary>
    /// A source with <c>RequiresReferencePrice</c> whose unit is wrong by a factor of 100, first hidden and accepted without the rule,
    /// then displayed: none of its prices reaches the comparison of an item page, the reference price or the cheapest marketplace.
    /// Variants 0 to 9 are priced by two other marketplaces, variant 10 by one, variant 11 by none.
    /// </summary>
    [Theory]
    [InlineData("100")]
    [InlineData("0.01")]
    public async Task PricesInAWrongUnitOfASourceThatNeedsAReferencePriceNeverShow(string wrongFactorText)
    {
        const string Guarded = "ProofGamma";
        const string ShownGuardedPrices =
            "SELECT COUNT(*) FROM marketplace_listing_summaries AS summary JOIN marketplaces AS marketplace ON marketplace.identifier = summary.marketplace_identifier "
            + "WHERE marketplace.connector_name = 'ProofGamma' AND (summary.lowest_price IS NOT NULL OR summary.highest_buy_order_price IS NOT NULL)";
        var wrongFactor = decimal.Parse(wrongFactorText, CultureInfo.InvariantCulture);
        var connectors = ConnectorNames.Select(name => new ProofConnector(name)).ToList();
        void SetPrices(ProofConnector connector, int variantCount, decimal factor)
        {
            for (var variantIndex = 0; variantIndex < variantCount; variantIndex++)
            {
                connector.Prices[ProofCatalogue.MarketHashNames[variantIndex]] = ((10m + variantIndex) * factor, 5);
            }
        }

        SetPrices(connectors[0], 11, 1m);
        SetPrices(connectors[1], 10, 1m);
        SetPrices(connectors[2], VariantCount, wrongFactor);

        // As on the server before the switch: hidden, without the rule, every wrong price stored.
        var hidden = CreateConfiguration(new Dictionary<string, string?> { [$"Connectors:{Guarded}:DisplayEnabled"] = "false" });
        await using (var provider = CreateProvider(hidden, new ProofCatalogueSource(), connectors))
        {
            await RunToCompletionAsync(provider, "MarketplaceConfigurationSyncJob");
            await RunToCompletionAsync(provider, "CatalogueImportJob");
            await PollAllAsync(provider);
            await RunToCompletionAsync(provider, "ReferencePriceJob");
        }

        Assert.Equal(VariantCount, await CountAsync(ShownGuardedPrices));

        var displayed = CreateConfiguration(new Dictionary<string, string?> { [$"Connectors:{Guarded}:RequiresReferencePrice"] = "true" });
        await using var displayedProvider = CreateProvider(displayed, new ProofCatalogueSource(), connectors);
        await RunToCompletionAsync(displayedProvider, "MarketplaceConfigurationSyncJob");
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM marketplaces WHERE connector_name = 'ProofGamma' AND is_displayed = 1"));
        await RunToCompletionAsync(displayedProvider, "ReferencePriceJob");
        await AssertGuardedPricesShownAsync(0);

        clock.Advance(TimeSpan.FromMinutes(31));
        await PollAllAsync(displayedProvider);
        await RunToCompletionAsync(displayedProvider, "ReferencePriceJob");
        await AssertGuardedPricesShownAsync(0);

        // In the right unit the ten prices that two marketplaces confirm show, and the other two stay hidden.
        SetPrices(connectors[2], VariantCount, 1m);
        clock.Advance(TimeSpan.FromMinutes(31));
        await PollAllAsync(displayedProvider);
        await RunToCompletionAsync(displayedProvider, "ReferencePriceJob");
        await AssertGuardedPricesShownAsync(10);

        // A unit that turns wrong later takes the shown prices away again.
        SetPrices(connectors[2], VariantCount, wrongFactor);
        clock.Advance(TimeSpan.FromMinutes(31));
        await PollAllAsync(displayedProvider);
        await RunToCompletionAsync(displayedProvider, "ReferencePriceJob");
        await AssertGuardedPricesShownAsync(0);

        async Task AssertGuardedPricesShownAsync(int expectedCount)
        {
            Assert.Equal(expectedCount, await CountAsync(ShownGuardedPrices));
            Assert.Equal(11, await CountAsync("SELECT COUNT(*) FROM reference_prices WHERE price BETWEEN 10 AND 20 AND lowest_price = price AND highest_price = price"));
            Assert.Equal(11, await CountAsync("SELECT COUNT(*) FROM reference_prices WHERE price IS NOT NULL"));
            if (expectedCount == 0)
            {
                Assert.Equal(0, await CountAsync(
                    "SELECT COUNT(*) FROM reference_prices JOIN marketplaces ON marketplaces.identifier = lowest_marketplace_identifier WHERE connector_name = 'ProofGamma'"));
            }

            var shownCount = 0;
            var otherCount = 0;
            // A provider of its own, so that no comparison comes from the cache of an earlier call.
            await using var pageProvider = CreateProvider(displayed, new ProofCatalogueSource(), connectors);
            await using var scope = pageProvider.CreateAsyncScope();
            var comparisonQuery = scope.ServiceProvider.GetRequiredService<IMarketplaceComparisonQuery>();
            foreach (var name in ProofCatalogue.MarketHashNames)
            {
                var variantIdentifier = await CountAsync("SELECT identifier FROM item_variants WHERE market_hash_name = @name", name);
                var comparison = await comparisonQuery.GetAsync((int)variantIdentifier, CancellationToken.None);
                shownCount += comparison!.Rows.Count(row => row.MarketplaceConnectorName == Guarded);
                otherCount += comparison.Rows.Count(row => row.MarketplaceConnectorName != Guarded);
            }

            Assert.Equal(expectedCount, shownCount);
            Assert.Equal(21, otherCount);
        }
    }

    /// <summary>
    /// The configuration of the proof: the job fragments of the Worker project as they are published, the connection
    /// string, and complete <c>Connectors</c>, <c>Marketplaces</c> and polling schedule sections for the three connectors
    /// (connector procedure C4). The kill switch is on, as an operator sets it.
    /// </summary>
    private IConfiguration CreateConfiguration(IReadOnlyDictionary<string, string?>? changes = null)
    {
        var builder = new ConfigurationBuilder();
        foreach (var fragmentName in WorkerFragmentNames)
        {
            builder.AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", fragmentName), optional: false);
        }

        var values = new Dictionary<string, string?>
        {
            ["ConnectionStrings:VirtualEconomyIndex"] = fixture.ConnectionString,
            ["HourlyRollup:VariantsPerStatement"] = "7", // The hours are stored in several ranges, none of which may be left out.
        };
        foreach (var name in ConnectorNames)
        {
            var slug = "proof-" + name["Proof".Length..].ToLowerInvariant();
            var connector = $"Connectors:{name}";
            values[$"{connector}:Enabled"] = "true";
            values[$"{connector}:DisplayEnabled"] = "true";
            values[$"{connector}:BaseAddress"] = $"https://{slug}.example.test/";
            values[$"{connector}:PollingIntervalSeconds"] = "300";
            values[$"{connector}:RateLimit:TokenLimit"] = "1";
            values[$"{connector}:RateLimit:TokensPerPeriod"] = "1";
            values[$"{connector}:RateLimit:PeriodSeconds"] = "150";
            values[$"{connector}:MaximumItemsPerCycle"] = "2000";
            values[$"{connector}:IncludeInReferencePrice"] = "true";
            values[$"{connector}:PriceBasis"] = "BuyerPays";
            values[$"{connector}:AttributionText"] = $"Prices from {name}";
            values[$"{connector}:TermsUrl"] = $"https://{slug}.example.test/terms";
            values[$"{connector}:TermsReviewedOnDate"] = "2027-01-01";

            var marketplace = $"Marketplaces:{name}";
            values[$"{marketplace}:Name"] = name;
            values[$"{marketplace}:Slug"] = slug;
            values[$"{marketplace}:WebsiteUrl"] = $"https://{slug}.example.test/";
            values[$"{marketplace}:MarketplaceType"] = "PeerToPeer";
            values[$"{marketplace}:QuoteCurrencyCode"] = "USD";
            values[$"{marketplace}:Fees:FeeModel"] = "Percentage";
            values[$"{marketplace}:AffiliateEnabled"] = "false";

            values[$"Jobs:ConnectorPollingJob:{name}:Enabled"] = "true";
            values[$"Jobs:ConnectorPollingJob:{name}:IntervalSeconds"] = "300";
        }

        return builder.AddInMemoryCollection(values).AddInMemoryCollection(changes ?? new Dictionary<string, string?>()).Build();
    }

    private ServiceProvider CreateProvider(IConfiguration configuration, ProofCatalogueSource catalogueSource, IEnumerable<ProofConnector> connectors)
    {
        return fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton(configuration);
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IHostApplicationLifetime, StoppingIsAFailure>();
            services.AddCacheInvalidationEventWriter();
            services.AddMarketplaceConfigurationSyncJob(configuration);

            services.AddSingleton<ICounterStrike2CatalogueSource>(catalogueSource);
            services.AddCatalogueImportJob(configuration);
            services.AddCatalogueContainerImport(configuration);

            services.AddPriceObservationWriter(configuration);
            services.AddMarketplaceListingSummaryWriter(configuration);
            services.AddObservationChangeWriter(configuration);
            services.AddVariantMatching(configuration);
            services.AddConnectorHealthRecorder(configuration);
            services.AddConnectorPollingJob(configuration);
            foreach (var connector in connectors)
            {
                services.AddSingleton<IMarketplaceConnector>(connector);
                services.AddOptions<ConnectorOptions>(connector.ConnectorName)
                    .Bind(configuration.GetSection($"Connectors:{connector.ConnectorName}"))
                    .ValidateDataAnnotations();
            }

            services.AddHourlyRollupJob(configuration);
            services.AddDailyRollupJob(configuration);
            services.AddDataRetentionJob(configuration);
            services.AddReferencePriceJob(configuration);
            services.AddMarketplaceComparisonQuery(configuration);
        });
    }

    /// <summary>Runs the three polling jobs once each, in the order of <see cref="ConnectorNames"/>.</summary>
    private async Task PollAllAsync(ServiceProvider provider)
    {
        foreach (var name in ConnectorNames)
        {
            var result = await RunToCompletionAsync(provider, JobScheduleReader.ConnectorPollingJobNamePrefix + name);
            Assert.Equal(0, result.FailedCount);
            Assert.NotEqual(PollingJob.DisabledSummary, result.Summary);
        }
    }

    /// <summary>
    /// Calls one job, step after step with its saved state, as the runner does, until it completes. Each step gets its own
    /// scope, and the job is looked up among the plain jobs and those of the job sources.
    /// </summary>
    private async Task<JobStepResult> RunToCompletionAsync(ServiceProvider provider, string jobName)
    {
        string? savedState = null;
        var runStartedAtUtc = clock.GetUtcNow().UtcDateTime;
        for (var step = 0; step < 100; step++)
        {
            await using var scope = provider.CreateAsyncScope();
            var jobs = scope.ServiceProvider.GetServices<IBackgroundJob>()
                .Concat(scope.ServiceProvider.GetServices<IBackgroundJobSource>().SelectMany(source => source.CreateJobs()));
            var job = Assert.Single(jobs, candidate => candidate.Name == jobName);
            var now = clock.GetUtcNow().UtcDateTime;
            var result = await job.RunStepAsync(
                new JobStepContext(step + 1, now, now.AddSeconds(45), runStartedAtUtc, null, savedState),
                CancellationToken.None);
            if (result.IsComplete)
            {
                return result;
            }

            savedState = result.SavedState;
        }

        throw new InvalidOperationException($"{jobName} did not complete in 100 steps.");
    }

    private async Task InsertObservationAsync(DateTime observedAtUtc)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "INSERT INTO price_observations (variant_identifier, marketplace_identifier, observed_at_utc, price, quantity) "
            + "SELECT MIN(variant.identifier), (SELECT identifier FROM marketplaces WHERE connector_name = 'ProofAlpha'), @time, 9.50, 1 FROM item_variants AS variant",
            connection);
        command.Parameters.AddWithValue("@time", observedAtUtc);
        Assert.Equal(1, await command.ExecuteNonQueryAsync());
    }

    private async Task<long> CountAsync(string commandText, object? parameter = null)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
#pragma warning disable CA2100 // The statements are constants of this class.
        await using var command = new MySqlCommand(commandText, connection);
#pragma warning restore CA2100
        if (parameter is not null)
        {
            command.Parameters.AddWithValue(parameter is string ? "@name" : "@time", parameter);
        }

        var value = await command.ExecuteScalarAsync();
        return value is null or DBNull ? 0 : Convert.ToInt64(value, CultureInfo.InvariantCulture);
    }

    /// <summary>Empties every table except the reference data the migrations seed, so the proof starts from an empty site.</summary>
    private async Task TruncateToReferenceDataAsync()
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        var tableNames = new List<string>();
        await using (var listCommand = new MySqlCommand(
            "SELECT table_name FROM information_schema.tables WHERE table_schema = DATABASE() AND table_type = 'BASE TABLE'",
            connection))
        await using (var reader = await listCommand.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                var tableName = reader.GetString(0);
                if (!ReferenceTableNames.Contains(tableName, StringComparer.OrdinalIgnoreCase))
                {
                    tableNames.Add(tableName);
                }
            }
        }

        await ExecuteAsync(connection, "SET FOREIGN_KEY_CHECKS = 0");
        try
        {
            foreach (var tableName in tableNames)
            {
                await ExecuteAsync(connection, $"TRUNCATE TABLE `{tableName.Replace("`", "``", StringComparison.Ordinal)}`");
            }
        }
        finally
        {
            await ExecuteAsync(connection, "SET FOREIGN_KEY_CHECKS = 1");
        }
    }

    private static async Task ExecuteAsync(MySqlConnection connection, string commandText)
    {
#pragma warning disable CA2100 // Table names come from information_schema, never from a caller.
        await using var command = new MySqlCommand(commandText, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>Empties the database again when the proof has finished.</summary>
    public sealed class ResetOnDispose : IAsyncLifetime
    {
        public DatabaseFixture? Fixture { get; set; }

        public Task InitializeAsync() => Task.CompletedTask;

        public Task DisposeAsync() => Fixture?.ResetAsync() ?? Task.CompletedTask;
    }

    /// <summary>The configuration sync job stops the application on a configuration error; in the proof that is a failure.</summary>
    private sealed class StoppingIsAFailure : IHostApplicationLifetime
    {
        public CancellationToken ApplicationStarted => CancellationToken.None;

        public CancellationToken ApplicationStopping => CancellationToken.None;

        public CancellationToken ApplicationStopped => CancellationToken.None;

        public void StopApplication() => throw new InvalidOperationException("A job asked to stop the application.");
    }
}
