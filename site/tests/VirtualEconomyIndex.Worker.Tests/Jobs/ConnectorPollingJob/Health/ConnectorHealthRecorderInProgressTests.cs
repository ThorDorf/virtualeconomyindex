using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Health;

/// <summary><see cref="IConnectorHealthRecorder.RecordInProgressAsync"/>: a step of a snapshot in preparation (decision DATA-9, task ING-060 step 3).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ConnectorHealthRecorderInProgressTests : IClassFixture<ConnectorHealthRecorderTests.ResetOnDispose>
{
    private static readonly DateTime FirstAttemptUtc = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly DatabaseFixture fixture;
    private readonly string connectorName = "InProgress" + Guid.NewGuid().ToString("N")[..12];

    public ConnectorHealthRecorderInProgressTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task After_a_success_it_keeps_the_success_the_counts_and_the_failure_count_and_sets_the_cursor_and_the_attempt()
    {
        await using var provider = CreateProvider();
        var recorder = provider.GetRequiredService<IConnectorHealthRecorder>();
        await recorder.RecordAsync(new ConnectorPollOutcome(connectorName, FirstAttemptUtc, true, 200, null, 10, 8, 2, 5, 1, "cursor-0"), default);
        var before = await ReadAsync();
        var attemptUtc = FirstAttemptUtc.AddMinutes(5);

        await recorder.RecordInProgressAsync(connectorName, attemptUtc, "cursor-1", default);

        var row = await ReadAsync();
        Assert.Equal(attemptUtc, row.LastAttemptAtUtc);
        Assert.Equal("cursor-1", row.ResumeCursor);
        Assert.Equal(FirstAttemptUtc, row.LastSuccessAtUtc);
        Assert.Equal(before with { LastAttemptAtUtc = attemptUtc, ResumeCursor = "cursor-1" }, row);
        Assert.Equal((10, 8, 2, 5, 1), (row.Fetched, row.Matched, row.Unmatched, row.Changed, row.Rejected));
        Assert.Equal(0, row.ConsecutiveFailureCount);
        Assert.Equal("Closed", row.CircuitState);
    }

    [Fact]
    public async Task After_a_failure_it_keeps_the_failure_count_and_error_and_a_null_cursor_keeps_the_stored_one()
    {
        await using var provider = CreateProvider();
        var recorder = provider.GetRequiredService<IConnectorHealthRecorder>();
        await recorder.RecordInProgressAsync(connectorName, FirstAttemptUtc, "cursor-1", default);
        await recorder.RecordAsync(new ConnectorPollOutcome(connectorName, FirstAttemptUtc.AddMinutes(5), false, 503, "boom", 0, 0, 0, 0, 0, null), default);
        await recorder.RecordAsync(new ConnectorPollOutcome(connectorName, FirstAttemptUtc.AddMinutes(10), false, 503, "boom", 0, 0, 0, 0, 0, null), default);

        await recorder.RecordInProgressAsync(connectorName, FirstAttemptUtc.AddMinutes(15), null, default);

        var row = await ReadAsync();
        Assert.Equal(2, row.ConsecutiveFailureCount);
        Assert.Equal("boom", row.LastError);
        Assert.Equal(503, row.LastStatusCode);
        Assert.Null(row.LastSuccessAtUtc);
        Assert.Equal("cursor-1", row.ResumeCursor);
        Assert.Equal(FirstAttemptUtc.AddMinutes(15), row.LastAttemptAtUtc);
    }

    [Fact]
    public async Task On_a_new_connector_it_inserts_a_row_without_a_success()
    {
        await using var provider = CreateProvider();
        var recorder = provider.GetRequiredService<IConnectorHealthRecorder>();

        await recorder.RecordInProgressAsync(connectorName, FirstAttemptUtc, "cursor-1", default);

        var row = await ReadAsync();
        Assert.Equal(FirstAttemptUtc, row.LastAttemptAtUtc);
        Assert.Null(row.LastSuccessAtUtc);
        Assert.Null(row.LastStatusCode);
        Assert.Null(row.LastError);
        Assert.Equal(0, row.ConsecutiveFailureCount);
        Assert.Equal((0, 0, 0, 0, 0), (row.Fetched, row.Matched, row.Unmatched, row.Changed, row.Rejected));
        Assert.Equal("cursor-1", row.ResumeCursor);
        Assert.Equal("cursor-1", await recorder.GetResumeCursorAsync(connectorName, default));
    }

    private ServiceProvider CreateProvider()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(FirstAttemptUtc));
        return fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddConnectorHealthRecorder(fixture.SampleConfiguration);
        });
    }

    private async Task<HealthRow> ReadAsync()
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT last_attempt_at_utc, last_success_at_utc, last_status_code, consecutive_failure_count, last_error, "
            + "last_fetched_count, last_matched_count, last_unmatched_count, last_changed_count, last_rejected_count, circuit_state, resume_cursor "
            + "FROM connector_health WHERE connector_name = @name";
        command.Parameters.AddWithValue("@name", connectorName);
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
            reader.GetString(10),
            reader.IsDBNull(11) ? null : reader.GetString(11));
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
        string CircuitState,
        string? ResumeCursor);
}
