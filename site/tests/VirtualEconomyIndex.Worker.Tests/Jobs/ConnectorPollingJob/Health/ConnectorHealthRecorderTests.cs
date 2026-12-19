using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Health;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ConnectorHealthRecorderTests : IClassFixture<ConnectorHealthRecorderTests.ResetOnDispose>
{
    private const string ConnectorName = "HealthTestConnector";
    private static readonly DateTime FirstAttemptUtc = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly DatabaseFixture fixture;

    public ConnectorHealthRecorderTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task FirstSuccessInsertsTheRow()
    {
        await using var scope = await CreateScopeAsync("FirstSuccess");
        await scope.Recorder.RecordAsync(Success(scope.Name, FirstAttemptUtc, fetched: 10, matched: 8, unmatched: 2, changed: 5, rejected: 1), default);

        var row = await scope.ReadAsync();
        Assert.Equal(FirstAttemptUtc, row.LastAttemptAtUtc);
        Assert.Equal(FirstAttemptUtc, row.LastSuccessAtUtc);
        Assert.Equal(0, row.ConsecutiveFailureCount);
        Assert.Null(row.LastError);
        Assert.Equal((10, 8, 2, 5, 1), (row.Fetched, row.Matched, row.Unmatched, row.Changed, row.Rejected));
        Assert.Equal("Closed", row.CircuitState);
    }

    [Fact]
    public async Task FailureAfterSuccessKeepsLastSuccessAndCounts()
    {
        await using var scope = await CreateScopeAsync("FailureAfterSuccess");
        await scope.Recorder.RecordAsync(Success(scope.Name, FirstAttemptUtc, fetched: 10, matched: 8, unmatched: 2, changed: 5, rejected: 1), default);
        DateTime failedAtUtc = FirstAttemptUtc.AddMinutes(5);
        await scope.Recorder.RecordAsync(Failure(scope.Name, failedAtUtc, "boom", statusCode: 500), default);

        var row = await scope.ReadAsync();
        Assert.Equal(failedAtUtc, row.LastAttemptAtUtc);
        Assert.Equal(FirstAttemptUtc, row.LastSuccessAtUtc);
        Assert.Equal(500, row.LastStatusCode);
        Assert.Equal("boom", row.LastError);
        Assert.Equal(1, row.ConsecutiveFailureCount);
        Assert.Equal((10, 8, 2, 5, 1), (row.Fetched, row.Matched, row.Unmatched, row.Changed, row.Rejected));
    }

    [Fact]
    public async Task FirstFailureInsertsTheRowWithoutSuccess()
    {
        await using var scope = await CreateScopeAsync("FirstFailure");
        await scope.Recorder.RecordAsync(Failure(scope.Name, FirstAttemptUtc, "boom", statusCode: null), default);

        var row = await scope.ReadAsync();
        Assert.Null(row.LastSuccessAtUtc);
        Assert.Null(row.LastStatusCode);
        Assert.Equal(1, row.ConsecutiveFailureCount);
    }

    [Fact]
    public async Task ThreeFailuresCountThreeAndSuccessResets()
    {
        await using var scope = await CreateScopeAsync("ThreeFailures");
        for (int attempt = 0; attempt < 3; attempt++)
        {
            await scope.Recorder.RecordAsync(Failure(scope.Name, FirstAttemptUtc.AddMinutes(attempt), "boom", statusCode: 503), default);
        }

        Assert.Equal(3, (await scope.ReadAsync()).ConsecutiveFailureCount);

        await scope.Recorder.RecordAsync(Success(scope.Name, FirstAttemptUtc.AddMinutes(10), fetched: 1, matched: 1, unmatched: 0, changed: 1, rejected: 0), default);

        var row = await scope.ReadAsync();
        Assert.Equal(0, row.ConsecutiveFailureCount);
        Assert.Null(row.LastError);
    }

    [Fact]
    public async Task QueryStringOfAUrlIsNeverStored()
    {
        await using var scope = await CreateScopeAsync("QueryString");
        string error = "GET https://api.example.test/v1/items?key=SECRET-VALUE&page=2 failed; see also http://other.test/a?token=abc.";
        await scope.Recorder.RecordAsync(Failure(scope.Name, FirstAttemptUtc, error, statusCode: 401), default);

        string stored = Assert.IsType<string>((await scope.ReadAsync()).LastError);
        Assert.DoesNotContain("?", stored, StringComparison.Ordinal);
        Assert.DoesNotContain("SECRET-VALUE", stored, StringComparison.Ordinal);
        Assert.DoesNotContain("token", stored, StringComparison.Ordinal);
        Assert.Contains("https://api.example.test/v1/items", stored, StringComparison.Ordinal);
        Assert.Contains("failed", stored, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ErrorIsCutToFiveHundredCharacters()
    {
        await using var scope = await CreateScopeAsync("LongError");
        await scope.Recorder.RecordAsync(Failure(scope.Name, FirstAttemptUtc, new string('x', 900), statusCode: 500), default);

        Assert.Equal(500, (await scope.ReadAsync()).LastError!.Length);
    }

    [Fact]
    public async Task ResumeCursorRoundTripsAndIsKeptWhenOutcomeHasNone()
    {
        await using var scope = await CreateScopeAsync("Cursor");
        Assert.Null(await scope.Recorder.GetResumeCursorAsync(scope.Name, default));

        await scope.Recorder.RecordAsync(Success(scope.Name, FirstAttemptUtc, 1, 1, 0, 1, 0) with { ResumeCursor = "page-7" }, default);
        Assert.Equal("page-7", await scope.Recorder.GetResumeCursorAsync(scope.Name, default));

        await scope.Recorder.RecordAsync(Failure(scope.Name, FirstAttemptUtc.AddMinutes(5), "boom", statusCode: 500), default);
        Assert.Equal("page-7", await scope.Recorder.GetResumeCursorAsync(scope.Name, default));

        await scope.Recorder.RecordAsync(Failure(scope.Name, FirstAttemptUtc.AddMinutes(6), "boom", statusCode: 500) with { ResumeCursor = "page-9" }, default);
        Assert.Equal("page-9", await scope.Recorder.GetResumeCursorAsync(scope.Name, default));
    }

    [Fact]
    public async Task PausedConnectorIsRecordedAsOpenUntilThePauseEnds()
    {
        await using var scope = await CreateScopeAsync("Paused");
        await scope.PauseAsync();

        await scope.Recorder.RecordAsync(Failure(scope.Name, FirstAttemptUtc, "paused", statusCode: 429), default);
        Assert.Equal("Open", (await scope.ReadAsync()).CircuitState);

        scope.Clock.Advance(TimeSpan.FromDays(1));
        await scope.Recorder.RecordAsync(Success(scope.Name, FirstAttemptUtc.AddDays(1), 1, 1, 0, 1, 0), default);
        Assert.Equal("Closed", (await scope.ReadAsync()).CircuitState);
    }

    [Fact]
    public void SanitiseErrorKeepsTextWithoutUrls()
    {
        Assert.Null(ConnectorHealthRecorder.SanitiseError(null));
        Assert.Equal("What? No url here", ConnectorHealthRecorder.SanitiseError("What? No url here"));
    }

    private static ConnectorPollOutcome Success(string name, DateTime at, int fetched, int matched, int unmatched, int changed, int rejected) =>
        new(name, at, true, 200, null, fetched, matched, unmatched, changed, rejected, null);

    private static ConnectorPollOutcome Failure(string name, DateTime at, string error, int? statusCode) =>
        new(name, at, false, statusCode, error, 0, 0, 0, 0, 0, null);

    private async Task<RecorderScope> CreateScopeAsync(string suffix)
    {
        var clock = new Microsoft.Extensions.Time.Testing.FakeTimeProvider(new DateTimeOffset(FirstAttemptUtc));
        var provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddConnectorHealthRecorder(fixture.SampleConfiguration);
        });
        var scope = new RecorderScope(provider, clock, $"{ConnectorName}{suffix}", fixture);
        await scope.DeleteAsync();
        return scope;
    }

    public sealed class ResetOnDispose(DatabaseFixture fixture) : IAsyncLifetime
    {
        public Task InitializeAsync() => Task.CompletedTask;

        public async Task DisposeAsync() => await fixture.ResetAsync();
    }

    private sealed record HealthRow(
        DateTime? LastAttemptAtUtc,
        DateTime? LastSuccessAtUtc,
        int? LastStatusCode,
        int ConsecutiveFailureCount,
        string? LastError,
        int Fetched,
        int Matched,
        int Unmatched,
        int Changed,
        int Rejected,
        string CircuitState);

    private sealed class RecorderScope(ServiceProvider provider, Microsoft.Extensions.Time.Testing.FakeTimeProvider clock, string name, DatabaseFixture fixture) : IAsyncDisposable
    {
        public string Name => name;

        public Microsoft.Extensions.Time.Testing.FakeTimeProvider Clock => clock;

        public IConnectorHealthRecorder Recorder => provider.GetRequiredService<IConnectorHealthRecorder>();

        public async Task DeleteAsync()
        {
            await using var connection = new MySqlConnection(fixture.ConnectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM connector_health WHERE connector_name = @name";
            command.Parameters.AddWithValue("@name", name);
            await command.ExecuteNonQueryAsync();
        }

        /// <summary>Pauses the connector the way production does: a 429 response through <see cref="ConnectorPauseHandler"/>.</summary>
        public async Task PauseAsync()
        {
            var options = new FixedOptionsMonitor(new ConnectorOptions());
            var handler = new ConnectorPauseHandler(
                name,
                provider.GetRequiredService<ConnectorPauseRegistry>(),
                options,
                clock,
                NullLogger<ConnectorPauseHandler>.Instance)
            {
                InnerHandler = new StatusHandler(HttpStatusCode.TooManyRequests),
            };
            using var client = new HttpClient(handler);
            await Assert.ThrowsAsync<ConnectorPausedException>(() => client.GetAsync("https://marketplace.example.test/items"));
        }

        public async Task<HealthRow> ReadAsync()
        {
            await using var connection = new MySqlConnection(fixture.ConnectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText =
                "SELECT last_attempt_at_utc, last_success_at_utc, last_status_code, consecutive_failure_count, last_error, "
                + "last_fetched_count, last_matched_count, last_unmatched_count, last_changed_count, last_rejected_count, circuit_state "
                + "FROM connector_health WHERE connector_name = @name";
            command.Parameters.AddWithValue("@name", name);
            await using var reader = await command.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync(), "connector_health has no row for the connector.");
            return new HealthRow(
                reader.IsDBNull(0) ? null : DateTime.SpecifyKind(reader.GetDateTime(0), DateTimeKind.Utc),
                reader.IsDBNull(1) ? null : DateTime.SpecifyKind(reader.GetDateTime(1), DateTimeKind.Utc),
                reader.IsDBNull(2) ? null : reader.GetInt32(2),
                reader.GetInt32(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.GetInt32(5),
                reader.GetInt32(6),
                reader.GetInt32(7),
                reader.GetInt32(8),
                reader.GetInt32(9),
                reader.GetString(10));
        }

        public async ValueTask DisposeAsync()
        {
            await DeleteAsync();
            await provider.DisposeAsync();
        }
    }

    private sealed class StatusHandler(HttpStatusCode statusCode) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(statusCode));
    }

    private sealed class FixedOptionsMonitor(ConnectorOptions value) : IOptionsMonitor<ConnectorOptions>
    {
        public ConnectorOptions CurrentValue => value;

        public ConnectorOptions Get(string? name) => value;

        public IDisposable? OnChange(Action<ConnectorOptions, string?> listener) => null;
    }
}
