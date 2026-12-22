using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.MarketplaceConfigurationSyncJob;
using VirtualEconomyIndex.Worker.Scheduling;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using JobUnderTest = VirtualEconomyIndex.Worker.Jobs.MarketplaceConfigurationSyncJob.MarketplaceConfigurationSyncJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.MarketplaceConfigurationSyncJob;

/// <summary>ING-015 step 6: the job against the sample database, with the marketplaces and indexes of the sample data cleared first.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MarketplaceConfigurationSyncJobIntegrationTests : IClassFixture<MarketplaceConfigurationSyncJobIntegrationTests.ResetOnDispose>
{
    private static readonly string[] ConnectorNames = ["Skinport", "Waxpeer", "CsFloat", "Dmarket"];

    private readonly DatabaseFixture fixture;

    public MarketplaceConfigurationSyncJobIntegrationTests(DatabaseFixture fixture, ResetOnDispose resetOnDispose)
    {
        this.fixture = fixture;
        resetOnDispose.Fixture = fixture;
    }

    public sealed class ResetOnDispose : IAsyncLifetime
    {
        public DatabaseFixture? Fixture { get; set; }

        public Task InitializeAsync() => Task.CompletedTask;

        public Task DisposeAsync() => Fixture?.ResetAsync() ?? Task.CompletedTask;
    }

    private sealed class RecordingLifetime : IHostApplicationLifetime
    {
        public int StopCount { get; private set; }

        public CancellationToken ApplicationStarted => CancellationToken.None;

        public CancellationToken ApplicationStopping => CancellationToken.None;

        public CancellationToken ApplicationStopped => CancellationToken.None;

        public void StopApplication() => StopCount++;
    }

    private static Dictionary<string, string?> FourConnectors()
    {
        var values = new Dictionary<string, string?>();
        var order = 0;
        foreach (var name in ConnectorNames)
        {
            order++;
            values[$"Marketplaces:{name}:Name"] = name;
            values[$"Marketplaces:{name}:Slug"] = name.ToLowerInvariant();
            values[$"Marketplaces:{name}:WebsiteUrl"] = $"https://{name.ToLowerInvariant()}.example.test";
            values[$"Marketplaces:{name}:MarketplaceType"] = order % 2 == 0 ? "OperatorStock" : "PeerToPeer";
            values[$"Marketplaces:{name}:QuoteCurrencyCode"] = "USD";
            values[$"Connectors:{name}:Enabled"] = "true";
            values[$"Connectors:{name}:DisplayEnabled"] = "true";
            values[$"Connectors:{name}:IncludeInReferencePrice"] = "true";
        }

        return values;
    }

    private async Task<(JobUnderTest Job, RecordingLifetime Lifetime, ServiceProvider Provider)> CreateJobAsync(Dictionary<string, string?> values)
    {
        await ClearAsync();
        return CreateJob(values);
    }

    private (JobUnderTest Job, RecordingLifetime Lifetime, ServiceProvider Provider) CreateJob(Dictionary<string, string?> values)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var lifetime = new RecordingLifetime();
        var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<IConfiguration>(configuration);
            services.AddSingleton<IHostApplicationLifetime>(lifetime);
            services.AddCacheInvalidationEventWriter();
            services.AddMarketplaceConfigurationSyncJob(configuration);
        });
        return (provider.CreateAsyncScope().ServiceProvider.GetRequiredService<JobUnderTest>(), lifetime, provider);
    }

    private JobStepContext Context()
    {
        var now = fixture.TimeProvider.GetUtcNow().UtcDateTime;
        return new JobStepContext(1, now, now.AddSeconds(45), now, null, null);
    }

    [Fact]
    public async Task FourConnectorsCreateFourRowsAndASecondRunChangesNothing()
    {
        var (job, lifetime, provider) = await CreateJobAsync(FourConnectors());
        await using (provider)
        {
            var first = await job.RunStepAsync(Context(), CancellationToken.None);
            var afterFirst = await SnapshotAsync();
            var second = await job.RunStepAsync(Context(), CancellationToken.None);
            var afterSecond = await SnapshotAsync();

            Assert.True(first.IsComplete);
            Assert.Equal(4, await ScalarAsync("SELECT COUNT(*) FROM marketplaces"));
            Assert.Equal(4, first.ProcessedCount);
            Assert.Equal(0, second.ProcessedCount);
            Assert.Equal(afterFirst, afterSecond);
            Assert.Equal(0, lifetime.StopCount);
            Assert.Equal(4, await ScalarAsync("SELECT COUNT(DISTINCT sort_order) FROM marketplaces WHERE permission_status = 'NotAsked' AND allows_api_redistribution = 0"));
            Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM cache_invalidation_events"));
        }
    }

    [Fact]
    public async Task TurningDisplayOffUpdatesTheRowAndWritesOneEdgePurgingEvent()
    {
        var values = FourConnectors();
        var (job, _, provider) = await CreateJobAsync(values);
        await using (provider)
        {
            await job.RunStepAsync(Context(), CancellationToken.None);
        }

        values["Connectors:Skinport:DisplayEnabled"] = "false";
        var (secondJob, _, secondProvider) = CreateJob(values);
        await using (secondProvider)
        {
            await secondJob.RunStepAsync(Context(), CancellationToken.None);
            await secondJob.RunStepAsync(Context(), CancellationToken.None);
        }

        Assert.Equal(0, await ScalarAsync("SELECT is_displayed FROM marketplaces WHERE connector_name = 'Skinport'"));
        Assert.Equal(3, await ScalarAsync("SELECT COUNT(*) FROM marketplaces WHERE is_displayed = 1"));
        Assert.Equal(1, await ScalarAsync("SELECT COUNT(*) FROM cache_invalidation_events WHERE purges_edge = 1 AND tag = CONCAT('marketplace:', (SELECT identifier FROM marketplaces WHERE connector_name = 'Skinport'))"));
        Assert.Equal(1, await ScalarAsync("SELECT COUNT(*) FROM cache_invalidation_events"));
    }

    [Fact]
    public async Task AKillSwitchUpdatesIsEnabledWithoutAPurge()
    {
        var values = FourConnectors();
        var (job, _, provider) = await CreateJobAsync(values);
        await using (provider)
        {
            await job.RunStepAsync(Context(), CancellationToken.None);
        }

        values["Connectors:Waxpeer:Enabled"] = "false";
        var (secondJob, _, secondProvider) = CreateJob(values);
        await using (secondProvider)
        {
            await secondJob.RunStepAsync(Context(), CancellationToken.None);
        }

        Assert.Equal(0, await ScalarAsync("SELECT is_enabled FROM marketplaces WHERE connector_name = 'Waxpeer'"));
        Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM cache_invalidation_events"));
    }

    [Fact]
    public async Task PermissionStatusAndSortOrderSurviveARun()
    {
        var values = FourConnectors();
        var (job, _, provider) = await CreateJobAsync(values);
        await using (provider)
        {
            await job.RunStepAsync(Context(), CancellationToken.None);
        }

        await ExecuteAsync("UPDATE marketplaces SET permission_status = 'Granted', sort_order = 77, allows_api_redistribution = 1 WHERE connector_name = 'Skinport'");
        values["Marketplaces:Skinport:Name"] = "Skinport Renamed";
        var (secondJob, _, secondProvider) = CreateJob(values);
        await using (secondProvider)
        {
            await secondJob.RunStepAsync(Context(), CancellationToken.None);
        }

        Assert.Equal(1, await ScalarAsync("SELECT COUNT(*) FROM marketplaces WHERE connector_name = 'Skinport' AND permission_status = 'Granted' AND sort_order = 77 AND allows_api_redistribution = 1 AND name = 'Skinport Renamed'"));
    }

    [Fact]
    public async Task IndexDefinitionsAreInsertedSkippedAndNeverOverwritten()
    {
        var values = FourConnectors();
        values["Indexes:Definitions:vei-cs2-100:Name"] = "VEI CS2 100";
        values["Indexes:Definitions:vei-cs2-100:GameSlug"] = "cs2";
        values["Indexes:Definitions:vei-cs2-100:BaseDateUtc"] = "2027-01-01";
        values["Indexes:Definitions:vei-skipped:Name"] = "Skipped";
        values["Indexes:Definitions:vei-skipped:GameSlug"] = "cs2";
        values["Indexes:Definitions:vei-direct:Name"] = "Direct";
        values["Indexes:Definitions:vei-direct:Weighting"] = "DirectValue";
        var (job, lifetime, provider) = await CreateJobAsync(values);
        await using (provider)
        {
            await job.RunStepAsync(Context(), CancellationToken.None);
            Assert.Equal(2, await ScalarAsync("SELECT COUNT(*) FROM `indexes`"));
            Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM `indexes` WHERE configuration_key = 'vei-skipped'"));
            Assert.Equal(1, await ScalarAsync("SELECT COUNT(*) FROM `indexes` WHERE configuration_key = 'vei-direct' AND status = 'Live' AND base_value = 0 AND base_date = '2027-01-01' AND game_identifier IS NULL"));
            Assert.Equal(1, await ScalarAsync("SELECT COUNT(*) FROM `indexes` WHERE configuration_key = 'vei-cs2-100' AND status = 'Draft' AND divisor = 1 AND base_value = 1000 AND base_date = '2027-01-01' AND game_identifier IS NOT NULL"));

            await ExecuteAsync("UPDATE `indexes` SET divisor = 2.5, status = 'Live', base_date = '2027-01-05', current_value = 1234.5 WHERE configuration_key = 'vei-cs2-100'");
            values["Indexes:Definitions:vei-cs2-100:Name"] = "VEI CS2 100 Renamed";
            var (secondJob, _, secondProvider) = CreateJob(values);
            await using var secondDisposable = secondProvider;
            await secondJob.RunStepAsync(Context(), CancellationToken.None);

            Assert.Equal(1, await ScalarAsync("SELECT COUNT(*) FROM `indexes` WHERE configuration_key = 'vei-cs2-100' AND name = 'VEI CS2 100 Renamed' AND base_date = '2027-01-05' AND divisor = 2.5 AND status = 'Live' AND current_value = 1234.5"));
            Assert.Equal(0, lifetime.StopCount);
        }
    }

    [Theory]
    [InlineData("MissingConnectors")]
    [InlineData("UnknownCurrency")]
    [InlineData("UnknownGame")]
    [InlineData("DuplicateSlug")]
    [InlineData("UnknownType")]
    public async Task EachConfigurationErrorStopsTheHostAndWritesNothing(string error)
    {
        var values = FourConnectors();
        switch (error)
        {
            case "MissingConnectors":
                values.Remove("Connectors:Dmarket:Enabled");
                values.Remove("Connectors:Dmarket:DisplayEnabled");
                values.Remove("Connectors:Dmarket:IncludeInReferencePrice");
                break;
            case "UnknownCurrency":
                values["Marketplaces:Dmarket:QuoteCurrencyCode"] = "ZZZ";
                break;
            case "UnknownGame":
                values["Indexes:Definitions:vei-x:Name"] = "X";
                values["Indexes:Definitions:vei-x:GameSlug"] = "no-such-game";
                values["Indexes:Definitions:vei-x:BaseDateUtc"] = "2027-01-01";
                break;
            case "DuplicateSlug":
                values["Marketplaces:Dmarket:Slug"] = "skinport";
                break;
            default:
                values["Marketplaces:Dmarket:MarketplaceType"] = "Bazaar";
                break;
        }

        var (job, lifetime, provider) = await CreateJobAsync(values);
        await using (provider)
        {
            await Assert.ThrowsAsync<MarketplaceConfigurationException>(() => job.RunStepAsync(Context(), CancellationToken.None));

            Assert.Equal(1, lifetime.StopCount);
            Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM marketplaces"));
            Assert.Equal(0, await ScalarAsync("SELECT COUNT(*) FROM `indexes`"));
        }
    }

    [Fact]
    public async Task ASlugOwnedByAnotherConnectorRowStopsTheHost()
    {
        var values = FourConnectors();
        var (job, lifetime, provider) = await CreateJobAsync(values);
        await using (provider)
        {
            await job.RunStepAsync(Context(), CancellationToken.None);
            values["Marketplaces:Dmarket:Slug"] = "skinport";
            var (secondJob, secondLifetime, secondProvider) = CreateJob(values);
            await using var secondDisposable = secondProvider;

            await Assert.ThrowsAsync<MarketplaceConfigurationException>(() => secondJob.RunStepAsync(Context(), CancellationToken.None));

            Assert.Equal(0, lifetime.StopCount);
            Assert.Equal(1, secondLifetime.StopCount);
            Assert.Equal(1, await ScalarAsync("SELECT COUNT(*) FROM marketplaces WHERE connector_name = 'Dmarket' AND slug = 'dmarket'"));
        }
    }

    [Fact]
    public void TheFragmentHoldsTheSchedule()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.MarketplaceConfigurationSyncJob.json");
        var configuration = new ConfigurationBuilder().AddJsonFile(path, optional: false).Build();

        Assert.Equal("true", configuration["Jobs:MarketplaceConfigurationSyncJob:Enabled"], ignoreCase: true);
        Assert.Equal("60", configuration["Jobs:MarketplaceConfigurationSyncJob:IntervalSeconds"]);
        Assert.Equal("true", configuration["Jobs:MarketplaceConfigurationSyncJob:RunAtStartup"], ignoreCase: true);
        Assert.Null(configuration["Jobs:MarketplaceConfigurationSyncJob:DailyAtUtc"]);
    }

    private async Task ClearAsync()
    {
        await ExecuteAsync("DELETE FROM cache_invalidation_events");
        await ExecuteAsync("DELETE FROM marketplaces");
        await ExecuteAsync("DELETE FROM `indexes`");
    }

    private async Task<string> SnapshotAsync()
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT CONCAT_WS('|', identifier, connector_name, slug, name, is_enabled, is_displayed, includes_in_reference_price, permission_status, sort_order) FROM marketplaces ORDER BY identifier",
            connection);
        var rows = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            rows.Add(reader.GetString(0));
        }

        return string.Join(';', rows);
    }

    private async Task ExecuteAsync(string statement)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using (var foreignKeys = new MySqlCommand("SET FOREIGN_KEY_CHECKS = 0", connection))
        {
            await foreignKeys.ExecuteNonQueryAsync();
        }

#pragma warning disable CA2100 // Test statements are constants built in this file.
        await using var command = new MySqlCommand(statement, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }

    private async Task<long> ScalarAsync(string statement)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
#pragma warning disable CA2100 // Test statements are constants built in this file.
        await using var command = new MySqlCommand(statement, connection);
#pragma warning restore CA2100
        return Convert.ToInt64(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }
}
