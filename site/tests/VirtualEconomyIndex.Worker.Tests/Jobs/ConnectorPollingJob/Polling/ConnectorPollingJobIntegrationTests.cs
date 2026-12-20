using System.Globalization;
using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;
using VirtualEconomyIndex.Worker.Scheduling;

using Job = VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling.ConnectorPollingJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Polling;

/// <summary>
/// The whole pipeline of architecture section 5.2 against the sample database, with a fake connector and the real matcher,
/// writer and health recorder. Each test creates its own marketplace and variants; the class loads the sample data again
/// when it has finished.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ConnectorPollingJobIntegrationTests : IClassFixture<ConnectorPollingJobDatabaseReset>, IAsyncLifetime
{
    private const int VariantCount = 5;
    private static readonly DateTime PollUtc = DatabaseFixture.SampleNowUtc.AddHours(2);

    private readonly DatabaseFixture fixture;
    private readonly string suffix = Guid.NewGuid().ToString("N")[..12];
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(PollUtc));
    private short marketplaceIdentifier;
    private int[] variantIdentifiers = [];

    public ConnectorPollingJobIntegrationTests(DatabaseFixture fixture, ConnectorPollingJobDatabaseReset databaseReset)
    {
        this.fixture = fixture;
        databaseReset.Fixture = fixture;
    }

    private string ConnectorName => "Polling" + suffix;

    public async Task InitializeAsync()
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var marketplace = new Marketplace
        {
            CreatedAtUtc = DatabaseFixture.SampleNowUtc,
            ConnectorName = ConnectorName,
            Slug = "polling-" + suffix,
            Name = "Polling " + suffix,
            WebsiteUrl = "https://example.test/",
            MarketplaceType = MarketplaceType.PeerToPeer,
            QuoteCurrencyIdentifier = 1,
            PermissionStatus = PermissionStatus.NotAsked,
        };
        var item = new Item
        {
            GameIdentifier = 1,
            ItemClassIdentifier = 1,
            SourceKey = "polling-" + suffix,
            Name = "Polling item " + suffix,
            Slug = "polling-item-" + suffix,
            Status = ItemStatus.Active,
            CreatedAtUtc = DatabaseFixture.SampleNowUtc,
            UpdatedAtUtc = DatabaseFixture.SampleNowUtc,
        };
        for (var index = 0; index < VariantCount; index++)
        {
            item.Variants.Add(new ItemVariant
            {
                GameIdentifier = 1,
                MarketHashName = Name(index),
                Slug = "variant-" + index.ToString(CultureInfo.InvariantCulture),
                Label = "Variant " + index.ToString(CultureInfo.InvariantCulture),
                SortOrder = (short)index,
                Status = ItemStatus.Active,
                CreatedAtUtc = DatabaseFixture.SampleNowUtc,
            });
        }

        context.Add(marketplace);
        context.Add(item);
        await context.SaveChangesAsync();
        marketplaceIdentifier = marketplace.Identifier;
        variantIdentifiers = item.Variants.OrderBy(variant => variant.SortOrder).Select(variant => variant.Identifier).ToArray();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task A_complete_snapshot_is_matched_written_and_recorded_and_an_invalid_observation_is_dropped()
    {
        var connector = Connector(completeSnapshot: true);
        connector.Observations.Add(Observation(0, 5m, 2));
        connector.Observations.Add(Observation(1, 6m, 3));
        connector.Observations.Add(Observation(2, -1m, 1));
        connector.Observations.Add(new MarketplaceObservation("Not in the catalogue " + suffix, null, 1m, "USD", 1, null, null, null, null, PollUtc, null));

        var result = await RunAsync(connector);

        Assert.True(result.IsComplete);
        Assert.Equal(4, result.ProcessedCount);
        Assert.Equal(1, result.FailedCount);
        Assert.Contains("matched=2 unmatched=1 invalid=1 changed=2", result.Summary, StringComparison.Ordinal);
        Assert.Equal(2, await CountObservationsAsync());
        var health = await ReadHealthAsync();
        Assert.Equal(PollUtc, health.LastSuccessAtUtc);
        Assert.Equal(0, health.ConsecutiveFailureCount);
        Assert.Equal(4, health.FetchedCount);
        Assert.Equal(2, health.MatchedCount);
        Assert.Equal(1, health.UnmatchedCount);
        Assert.Equal(2, health.ChangedCount);
        Assert.Null(connector.LastContext!.ResumeCursor);
        Assert.Equal("cs2", connector.LastContext.GameSlug);
        Assert.Empty(connector.LastContext.RequestedMarketHashNames);
    }

    [Fact]
    public async Task Running_the_job_twice_with_the_same_input_changes_no_row()
    {
        var connector = Connector(completeSnapshot: true);
        connector.Observations.Add(Observation(0, 5m, 2));
        connector.Observations.Add(Observation(1, 6m, 3));
        await RunAsync(connector);
        var observationsAfterFirstRun = await CountObservationsAsync();
        var summariesAfterFirstRun = await ReadSummariesAsync();

        var second = await RunAsync(connector);

        Assert.Contains("changed=0", second.Summary, StringComparison.Ordinal);
        Assert.Equal(observationsAfterFirstRun, await CountObservationsAsync());
        Assert.Equal(summariesAfterFirstRun, await ReadSummariesAsync());
    }

    [Fact]
    public async Task A_failed_complete_snapshot_writes_no_observation_records_the_failure_and_throws()
    {
        var connector = Connector(completeSnapshot: true);
        connector.Observations.Add(Observation(0, 5m, 2));
        connector.Observations.Add(Observation(1, 6m, 3));
        connector.Failure = new HttpRequestException("Server error at https://example.test/items?key=secret", null, HttpStatusCode.BadGateway);

        var exception = await Assert.ThrowsAsync<HttpRequestException>(() => RunAsync(connector));

        Assert.Same(connector.Failure, exception);
        Assert.Equal(0, await CountObservationsAsync());
        var health = await ReadHealthAsync();
        Assert.Null(health.LastSuccessAtUtc);
        Assert.Equal(1, health.ConsecutiveFailureCount);
        Assert.Equal(502, health.LastStatusCode);
        Assert.DoesNotContain("secret", health.LastError, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_complete_snapshot_that_does_not_finish_within_the_step_budget_writes_nothing_and_fails()
    {
        var connector = Connector(completeSnapshot: true);
        for (var index = 0; index < VariantCount; index++)
        {
            connector.Observations.Add(Observation(index, 5m, 1));
        }

        connector.Clock = clock;
        connector.AdvancePerObservation = TimeSpan.FromSeconds(10);

        await Assert.ThrowsAsync<TimeoutException>(() => RunAsync(connector, deadlineUtc: PollUtc.AddSeconds(25)));

        Assert.Equal(0, await CountObservationsAsync());
        Assert.Equal(1, (await ReadHealthAsync()).ConsecutiveFailureCount);
    }

    [Fact]
    public async Task A_failed_cursor_connector_writes_the_rows_it_received_and_stores_its_cursor()
    {
        var connector = Connector(completeSnapshot: false);
        connector.Observations.Add(Observation(0, 5m, 2) with { NextResumeCursor = "page-1" });
        connector.Observations.Add(Observation(1, 6m, 3) with { NextResumeCursor = "page-2" });
        connector.Failure = new HttpRequestException("Server error", null, HttpStatusCode.ServiceUnavailable);

        await Assert.ThrowsAsync<HttpRequestException>(() => RunAsync(connector));

        Assert.Equal(2, await CountObservationsAsync());
        var health = await ReadHealthAsync();
        Assert.Equal("page-2", health.ResumeCursor);
        Assert.Equal(1, health.ConsecutiveFailureCount);
        Assert.Equal(503, health.LastStatusCode);
    }

    [Fact]
    public async Task A_cursor_connector_stops_at_the_step_deadline_writes_its_rows_and_continues_from_its_cursor()
    {
        var connector = Connector(completeSnapshot: false);
        for (var index = 0; index < VariantCount; index++)
        {
            connector.Observations.Add(Observation(index, 5m, 1) with { NextResumeCursor = "offset-" + index.ToString(CultureInfo.InvariantCulture) });
        }

        connector.Clock = clock;
        connector.AdvancePerObservation = TimeSpan.FromSeconds(10);

        var result = await RunAsync(connector, deadlineUtc: PollUtc.AddSeconds(25));

        Assert.True(result.IsComplete);
        Assert.Equal(3, result.ProcessedCount);
        Assert.Equal(3, await CountObservationsAsync());
        Assert.Equal("offset-2", (await ReadHealthAsync()).ResumeCursor);

        connector.Observations.Clear();
        await RunAsync(connector);
        Assert.Equal("offset-2", connector.LastContext!.ResumeCursor);
    }

    [Fact]
    public async Task A_paused_connector_is_recorded_with_its_status_code_and_the_step_completes()
    {
        var connector = Connector(completeSnapshot: true);
        var resumeAtUtc = PollUtc.AddMinutes(15);
        connector.Failure = new ConnectorPausedException(ConnectorName, resumeAtUtc, 429);

        var result = await RunAsync(connector);

        Assert.True(result.IsComplete);
        Assert.Equal(1, result.FailedCount);
        Assert.Equal($"paused until {resumeAtUtc:O}", result.Summary);
        var health = await ReadHealthAsync();
        Assert.Equal(429, health.LastStatusCode);
        Assert.Equal(1, health.ConsecutiveFailureCount);
    }

    [Fact]
    public async Task The_item_list_holds_the_variants_with_the_highest_listed_value_cut_to_the_maximum()
    {
        await AddReferencePricesAsync();
        var connector = Connector(completeSnapshot: false, requiresItemList: true);

        await RunAsync(connector, maximumItemsPerCycle: 2);

        Assert.Equal([Name(0), Name(2)], connector.LastContext!.RequestedMarketHashNames);
    }

    [Fact]
    public async Task Variants_without_a_reference_price_come_last_by_identifier()
    {
        await AddReferencePricesAsync();
        var connector = Connector(completeSnapshot: false, requiresItemList: true);

        await RunAsync(connector, maximumItemsPerCycle: 1_000_000);

        var requested = connector.LastContext!.RequestedMarketHashNames;
        Assert.Equal([Name(0), Name(2), Name(1)], requested.Take(3));
        Assert.Equal([Name(3), Name(4)], requested.TakeLast(2));
        Assert.Equal(requested.Count, requested.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public async Task A_game_without_variants_is_not_polled_and_the_step_completes_without_a_request()
    {
        var gameSlug = "novariants-" + suffix[..8];
        await using (var provider = fixture.CreateServiceProvider(_ => { }))
        {
            await using var scope = provider.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
            context.Add(new Game
            {
                Slug = gameSlug,
                Name = "No variants " + suffix,
                ShortName = "NV",
                EconomyType = EconomyType.SteamCommunityMarket,
                IsReleased = true,
                SortOrder = 99,
                CreatedAtUtc = DatabaseFixture.SampleNowUtc,
            });
            await context.SaveChangesAsync();
        }

        try
        {
            var connector = Connector(completeSnapshot: true);
            connector.Observations.Add(Observation(0, 5m, 2));

            var result = await RunAsync(connector, gameSlug: gameSlug);

            Assert.True(result.IsComplete);
            Assert.Equal(0, result.ProcessedCount);
            Assert.Equal(Job.NoVariantsSummaryPrefix + " " + gameSlug, result.Summary);
            Assert.Equal(0, connector.FetchCallCount);
            Assert.Equal(0, await CountObservationsAsync());
        }
        finally
        {
            // The database reset keeps the games table, and other jobs read every game.
            await using var provider = fixture.CreateServiceProvider(_ => { });
            await using var scope = provider.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
            await context.Set<Game>().Where(game => game.Slug == gameSlug).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task A_missing_marketplace_row_fails_with_the_name_of_the_job_that_creates_it()
    {
        var connector = new ScriptedConnector("NoMarketplace" + suffix, new ConnectorCapabilities(ReturnsCompleteSnapshot: true, RequiresItemList: false));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => RunAsync(connector));

        Assert.Contains("MarketplaceConfigurationSyncJob", exception.Message, StringComparison.Ordinal);
        Assert.Equal(0, connector.FetchCallCount);
    }

    private string Name(int index) => "Polling variant " + suffix + " " + index.ToString(CultureInfo.InvariantCulture);

    private ScriptedConnector Connector(bool completeSnapshot, bool requiresItemList = false)
    {
        return new ScriptedConnector(ConnectorName, new ConnectorCapabilities(completeSnapshot, requiresItemList));
    }

    private MarketplaceObservation Observation(int index, decimal price, int quantity)
    {
        return new MarketplaceObservation(Name(index), null, price, "USD", quantity, null, null, null, null, PollUtc, null);
    }

    private async Task<JobStepResult> RunAsync(ScriptedConnector connector, DateTime? deadlineUtc = null, int maximumItemsPerCycle = 2000, string? gameSlug = null)
    {
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddPriceObservationWriter(fixture.SampleConfiguration);
            services.AddMarketplaceListingSummaryWriter(fixture.SampleConfiguration);
            services.AddObservationChangeWriter(fixture.SampleConfiguration);
            services.AddVariantMatching(fixture.SampleConfiguration);
            services.AddConnectorHealthRecorder(fixture.SampleConfiguration);
            services.AddConnectorPollingJob(fixture.SampleConfiguration);
            services.AddSingleton<IMarketplaceConnector>(connector);
            if (gameSlug is not null)
            {
                services.Configure<ConnectorPollingOptions>(options => options.DefaultGameSlug = gameSlug);
            }

            services.Configure<ConnectorOptions>(connector.ConnectorName, options =>
            {
                options.Enabled = true;
                options.BaseAddress = "https://example.test/";
                options.PollingIntervalSeconds = 300;
                options.MaximumItemsPerCycle = maximumItemsPerCycle;
            });
        });
        await using var scope = provider.CreateAsyncScope();
        var job = Assert.Single(scope.ServiceProvider.GetRequiredService<ConnectorPollingJobSource>().CreateJobs());
        Assert.Equal("ConnectorPollingJob:" + connector.ConnectorName, job.Name);

        var now = clock.GetUtcNow().UtcDateTime;
        return await job.RunStepAsync(
            new JobStepContext(1, now, deadlineUtc ?? now.AddSeconds(45), now, null, null),
            CancellationToken.None);
    }

    private async Task AddReferencePricesAsync()
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        // Above every listed value already stored, so these three variants lead the list whatever other tests wrote.
        var highestListedValue = await context.Set<ReferencePrice>().MaxAsync(referencePrice => (decimal?)referencePrice.ListedValue) ?? 0m;
        decimal[] listedValues = [highestListedValue + 3m, highestListedValue + 1m, highestListedValue + 2m];
        for (var index = 0; index < listedValues.Length; index++)
        {
            context.Add(new ReferencePrice
            {
                VariantIdentifier = variantIdentifiers[index],
                Price = 1m,
                MarketplaceCount = 1,
                ListedValue = listedValues[index],
                PriceChangedAtUtc = DatabaseFixture.SampleNowUtc,
                CalculatedAtUtc = DatabaseFixture.SampleNowUtc,
            });
        }

        await context.SaveChangesAsync();
    }

    private async Task<int> CountObservationsAsync()
    {
        return Convert.ToInt32(await ScalarAsync("SELECT COUNT(*) FROM price_observations WHERE marketplace_identifier = @marketplace"), CultureInfo.InvariantCulture);
    }

    private async Task<string> ReadSummariesAsync()
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT variant_identifier, lowest_price, quantity, last_changed_at_utc FROM marketplace_listing_summaries "
            + "WHERE marketplace_identifier = @marketplace ORDER BY variant_identifier",
            connection);
        command.Parameters.AddWithValue("@marketplace", marketplaceIdentifier);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<string>();
        while (await reader.ReadAsync())
        {
            rows.Add(string.Join(
                "|",
                Enumerable.Range(0, reader.FieldCount).Select(ordinal => Convert.ToString(reader.GetValue(ordinal), CultureInfo.InvariantCulture))));
        }

        return string.Join(";", rows);
    }

    private async Task<object?> ScalarAsync(string commandText)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
#pragma warning disable CA2100 // The statements are constants of this class.
        await using var command = new MySqlCommand(commandText, connection);
#pragma warning restore CA2100
        command.Parameters.AddWithValue("@marketplace", marketplaceIdentifier);
        return await command.ExecuteScalarAsync();
    }

    private async Task<HealthRow> ReadHealthAsync()
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT last_success_at_utc, last_status_code, consecutive_failure_count, last_error, last_fetched_count, "
            + "last_matched_count, last_unmatched_count, last_changed_count, resume_cursor FROM connector_health WHERE connector_name = @name",
            connection);
        command.Parameters.AddWithValue("@name", ConnectorName);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync(), "No connector_health row was written.");
        return new HealthRow(
            reader.IsDBNull(0) ? null : DateTime.SpecifyKind(reader.GetDateTime(0), DateTimeKind.Utc),
            reader.IsDBNull(1) ? null : Convert.ToInt32(reader.GetValue(1), CultureInfo.InvariantCulture),
            reader.GetInt32(2),
            reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
            reader.GetInt32(4),
            reader.GetInt32(5),
            reader.GetInt32(6),
            reader.GetInt32(7),
            reader.IsDBNull(8) ? null : reader.GetString(8));
    }

    private sealed record HealthRow(
        DateTime? LastSuccessAtUtc,
        int? LastStatusCode,
        int ConsecutiveFailureCount,
        string LastError,
        int FetchedCount,
        int MatchedCount,
        int UnmatchedCount,
        int ChangedCount,
        string? ResumeCursor);
}
