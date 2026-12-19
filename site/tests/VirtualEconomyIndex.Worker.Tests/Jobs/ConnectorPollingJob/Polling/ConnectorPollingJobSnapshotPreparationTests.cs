using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Context;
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
/// The prepared-snapshot path of the polling job (decision DATA-9, task ING-060 step 5) with a scripted connector and
/// in-memory writer and health recorder. The job reads the game and the marketplace row before it asks the connector to
/// prepare, so these tests read them from the sample database; nothing else touches it.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ConnectorPollingJobSnapshotPreparationTests : IClassFixture<ConnectorPollingJobDatabaseReset>, IAsyncLifetime
{
    private static readonly DateTime PollUtc = DatabaseFixture.SampleNowUtc.AddHours(3);

    private readonly DatabaseFixture fixture;
    private readonly string suffix = Guid.NewGuid().ToString("N")[..12];
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(PollUtc));
    private readonly RecordingHealthRecorder healthRecorder = new();
    private readonly RecordingObservationChangeWriter writer = new();

    public ConnectorPollingJobSnapshotPreparationTests(DatabaseFixture fixture, ConnectorPollingJobDatabaseReset databaseReset)
    {
        this.fixture = fixture;
        databaseReset.Fixture = fixture;
    }

    private string ConnectorName => "Preparing" + suffix;

    public async Task InitializeAsync()
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        context.Add(new Marketplace
        {
            CreatedAtUtc = DatabaseFixture.SampleNowUtc,
            ConnectorName = ConnectorName,
            Slug = "preparing-" + suffix,
            Name = "Preparing " + suffix,
            WebsiteUrl = "https://example.test/",
            MarketplaceType = MarketplaceType.PeerToPeer,
            QuoteCurrencyIdentifier = 1,
            PermissionStatus = PermissionStatus.NotAsked,
        });
        await context.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Three_steps_in_preparation_fetch_and_write_nothing_and_the_ready_step_applies_one_complete_snapshot()
    {
        var connector = Connector();
        connector.Preparations.Enqueue(InProgress("cursor-1", 100, "downloading 1 of 4 MB"));
        connector.Preparations.Enqueue(InProgress("cursor-2", 200, "downloading 2 of 4 MB"));
        connector.Preparations.Enqueue(InProgress("cursor-3", 300, "reading 3 of 4 MB"));
        connector.Preparations.Enqueue(Ready("cursor-4"));
        connector.Observations.Add(Observation("Kilowatt Case"));

        string[] summaries = ["downloading 1 of 4 MB", "downloading 2 of 4 MB", "reading 3 of 4 MB"];
        for (var step = 1; step <= 3; step++)
        {
            var result = await RunAsync(connector);

            Assert.False(result.IsComplete);
            Assert.Equal(Job.SnapshotInPreparationSavedState, result.SavedState);
            Assert.Equal(0, result.ProcessedCount);
            Assert.Equal(0, result.FailedCount);
            Assert.Equal(400 - (step * 100), result.RemainingCount);
            Assert.StartsWith(Job.SnapshotInPreparationSummaryPrefix, result.Summary, StringComparison.Ordinal);
            Assert.EndsWith(summaries[step - 1], result.Summary, StringComparison.Ordinal);
            Assert.Equal(0, connector.FetchCallCount);
            Assert.Empty(writer.Batches);
            Assert.Empty(healthRecorder.Outcomes);
            Assert.Equal("cursor-" + step, healthRecorder.InProgressAttempts[^1].ResumeCursor);
            Assert.Equal(PollUtc, healthRecorder.InProgressAttempts[^1].AttemptedAtUtc);
        }

        var ready = await RunAsync(connector);

        Assert.True(ready.IsComplete);
        Assert.Equal([null, "cursor-1", "cursor-2", "cursor-3"], connector.PreparationCalls.Select(call => call.Context.ResumeCursor));
        Assert.Equal(1, connector.FetchCallCount);
        Assert.Equal("cursor-4", connector.LastFetchContext!.ResumeCursor);
        var batch = Assert.Single(writer.Batches);
        Assert.True(batch.IsCompleteSnapshot);
        var outcome = Assert.Single(healthRecorder.Outcomes);
        Assert.True(outcome.Succeeded);
        Assert.Equal("cursor-4", outcome.ResumeCursor);
        Assert.Equal(1, outcome.FetchedCount);
    }

    [Fact]
    public async Task The_step_deadline_is_passed_to_the_preparation()
    {
        var connector = Connector();
        connector.Preparations.Enqueue(InProgress("cursor-1", 1, "starting"));

        await RunAsync(connector, deadlineUtc: PollUtc.AddSeconds(30));

        Assert.Equal(PollUtc.AddSeconds(30), Assert.Single(connector.PreparationCalls).DeadlineUtc);
    }

    [Fact]
    public async Task A_ready_snapshot_with_too_little_time_left_is_left_for_the_next_step()
    {
        var connector = Connector();
        connector.Preparations.Enqueue(Ready("cursor-ready"));
        connector.Observations.Add(Observation("Kilowatt Case"));

        var result = await RunAsync(connector, deadlineUtc: PollUtc.AddSeconds(19));

        Assert.False(result.IsComplete);
        Assert.Equal(Job.SnapshotReadySummary, result.Summary);
        Assert.Equal(Job.SnapshotInPreparationSavedState, result.SavedState);
        Assert.Equal(0, connector.FetchCallCount);
        Assert.Empty(writer.Batches);
        Assert.Empty(healthRecorder.Outcomes);
        Assert.Equal("cursor-ready", Assert.Single(healthRecorder.InProgressAttempts).ResumeCursor);
    }

    [Fact]
    public async Task A_throwing_preparation_writes_nothing_keeps_the_stored_cursor_and_rethrows()
    {
        var connector = Connector();
        var failure = new HttpRequestException("Server error", null, HttpStatusCode.ServiceUnavailable);
        connector.Preparations.Enqueue(failure);
        healthRecorder.StoredResumeCursor = "cursor-before";

        var exception = await Assert.ThrowsAsync<HttpRequestException>(() => RunAsync(connector));

        Assert.Same(failure, exception);
        Assert.Equal("cursor-before", Assert.Single(connector.PreparationCalls).Context.ResumeCursor);
        Assert.Equal(0, connector.FetchCallCount);
        Assert.Empty(writer.Batches);
        Assert.Empty(healthRecorder.InProgressAttempts);
        var outcome = Assert.Single(healthRecorder.Outcomes);
        Assert.False(outcome.Succeeded);
        Assert.Equal(503, outcome.StatusCode);
        Assert.Null(outcome.ResumeCursor);
        Assert.Equal("cursor-before", healthRecorder.StoredResumeCursor);
    }

    [Fact]
    public async Task A_pause_during_preparation_is_recorded_with_its_status_code_and_the_step_completes()
    {
        var connector = Connector();
        var resumeAtUtc = PollUtc.AddMinutes(15);
        connector.Preparations.Enqueue(new ConnectorPausedException(ConnectorName, resumeAtUtc, 429));

        var result = await RunAsync(connector);

        Assert.True(result.IsComplete);
        Assert.Equal(1, result.FailedCount);
        Assert.Equal($"paused until {resumeAtUtc:O}", result.Summary);
        Assert.Empty(writer.Batches);
        var outcome = Assert.Single(healthRecorder.Outcomes);
        Assert.False(outcome.Succeeded);
        Assert.Equal(429, outcome.StatusCode);
    }

    [Fact]
    public async Task A_preparing_connector_without_a_complete_snapshot_fails_with_its_name()
    {
        var connector = new PreparingScriptedConnector(ConnectorName, new ConnectorCapabilities(ReturnsCompleteSnapshot: false, RequiresItemList: false));
        connector.Preparations.Enqueue(Ready("cursor"));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => RunAsync(connector));

        Assert.Contains(ConnectorName, exception.Message, StringComparison.Ordinal);
        Assert.Empty(connector.PreparationCalls);
        Assert.Equal(0, connector.FetchCallCount);
        Assert.Empty(writer.Batches);
    }

    [Fact]
    public async Task An_emission_stopped_by_the_step_deadline_writes_nothing_and_still_stores_the_cursor_of_the_preparation()
    {
        var connector = Connector();
        connector.Preparations.Enqueue(Ready("cursor-ready"));
        connector.Observations.Add(Observation("Kilowatt Case"));
        connector.Observations.Add(Observation("Recoil Case"));
        connector.Observations.Add(Observation("Kilowatt Case Key"));
        connector.Clock = clock;
        connector.AdvancePerObservation = TimeSpan.FromSeconds(20);

        await Assert.ThrowsAsync<TimeoutException>(() => RunAsync(connector, deadlineUtc: PollUtc.AddSeconds(30)));

        Assert.Empty(writer.Batches);
        var outcome = Assert.Single(healthRecorder.Outcomes);
        Assert.False(outcome.Succeeded);
        Assert.Equal("cursor-ready", outcome.ResumeCursor);
        Assert.Equal("cursor-ready", healthRecorder.StoredResumeCursor);
    }

    private static SnapshotPreparation InProgress(string cursor, long completedUnits, string summary) =>
        new(SnapshotPreparationStatus.InProgress, cursor, completedUnits, 400, summary);

    private static SnapshotPreparation Ready(string cursor) =>
        new(SnapshotPreparationStatus.Ready, cursor, 400, 400, "ready");

    private static MarketplaceObservation Observation(string marketHashName) =>
        new(marketHashName, null, 1m, "USD", 1, null, null, null, null, PollUtc, null);

    private PreparingScriptedConnector Connector() =>
        new(ConnectorName, new ConnectorCapabilities(ReturnsCompleteSnapshot: true, RequiresItemList: false));

    private async Task<JobStepResult> RunAsync(PreparingScriptedConnector connector, DateTime? deadlineUtc = null)
    {
        await using var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IConnectorHealthRecorder>(healthRecorder);
            services.AddSingleton<IObservationChangeWriter>(writer);
            services.AddSingleton<IVariantMatcher>(new EmptyVariantMatcher());
            services.AddConnectorPollingJob(fixture.SampleConfiguration);
            services.AddSingleton<IMarketplaceConnector>(connector);
            services.Configure<ConnectorOptions>(connector.ConnectorName, options =>
            {
                options.Enabled = true;
                options.BaseAddress = "https://example.test/";
                options.PollingIntervalSeconds = 300;
            });
        });
        await using var scope = provider.CreateAsyncScope();
        var job = Assert.Single(scope.ServiceProvider.GetRequiredService<ConnectorPollingJobSource>().CreateJobs());

        var now = clock.GetUtcNow().UtcDateTime;
        return await job.RunStepAsync(
            new JobStepContext(1, now, deadlineUtc ?? now.AddSeconds(45), now, null, null),
            CancellationToken.None);
    }
}
