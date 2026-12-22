using System.Text.RegularExpressions;
using MySqlConnector;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;

/// <summary>
/// <see cref="IConnectorHealthRecorder"/> on the columns of data model section 2.6: one
/// <c>INSERT ... ON DUPLICATE KEY UPDATE</c> by <c>connector_name</c>, parameterised, through the singleton
/// <see cref="MySqlDataSource"/>.
/// </summary>
public sealed partial class ConnectorHealthRecorder(MySqlDataSource dataSource, ConnectorPauseRegistry pauseRegistry) : IConnectorHealthRecorder
{
    /// <summary>Length of <c>connector_health.last_error</c> (<c>VARCHAR(500)</c>).</summary>
    public const int MaximumErrorLength = 500;

    private const string SuccessStatement =
        "INSERT INTO connector_health (connector_name, last_attempt_at_utc, last_success_at_utc, last_status_code, "
        + "consecutive_failure_count, last_error, last_fetched_count, last_matched_count, last_unmatched_count, "
        + "last_changed_count, last_rejected_count, circuit_state, resume_cursor) "
        + "VALUES (@connectorName, @attemptedAtUtc, @attemptedAtUtc, @statusCode, 0, NULL, @fetchedCount, @matchedCount, "
        + "@unmatchedCount, @changedCount, @rejectedCount, @circuitState, @resumeCursor) "
        + "ON DUPLICATE KEY UPDATE last_attempt_at_utc = @attemptedAtUtc, last_success_at_utc = @attemptedAtUtc, "
        + "last_status_code = @statusCode, consecutive_failure_count = 0, last_error = NULL, "
        + "last_fetched_count = @fetchedCount, last_matched_count = @matchedCount, last_unmatched_count = @unmatchedCount, "
        + "last_changed_count = @changedCount, last_rejected_count = @rejectedCount, circuit_state = @circuitState, "
        + "resume_cursor = COALESCE(@resumeCursor, resume_cursor)";

    private const string FailureStatement =
        "INSERT INTO connector_health (connector_name, last_attempt_at_utc, last_success_at_utc, last_status_code, "
        + "consecutive_failure_count, last_error, last_fetched_count, last_matched_count, last_unmatched_count, "
        + "last_changed_count, last_rejected_count, circuit_state, resume_cursor) "
        + "VALUES (@connectorName, @attemptedAtUtc, NULL, @statusCode, 1, @error, 0, 0, 0, 0, 0, @circuitState, @resumeCursor) "
        + "ON DUPLICATE KEY UPDATE last_attempt_at_utc = @attemptedAtUtc, last_status_code = @statusCode, "
        + "last_error = @error, consecutive_failure_count = consecutive_failure_count + 1, circuit_state = @circuitState, "
        + "resume_cursor = COALESCE(@resumeCursor, resume_cursor)";

    private const string InProgressStatement =
        "INSERT INTO connector_health (connector_name, last_attempt_at_utc, last_success_at_utc, last_status_code, "
        + "consecutive_failure_count, last_error, last_fetched_count, last_matched_count, last_unmatched_count, "
        + "last_changed_count, last_rejected_count, circuit_state, resume_cursor) "
        + "VALUES (@connectorName, @attemptedAtUtc, NULL, NULL, 0, NULL, 0, 0, 0, 0, 0, @circuitState, @resumeCursor) "
        + "ON DUPLICATE KEY UPDATE last_attempt_at_utc = @attemptedAtUtc, circuit_state = @circuitState, "
        + "resume_cursor = COALESCE(@resumeCursor, resume_cursor)";

    private const string SelectResumeCursorStatement =
        "SELECT resume_cursor FROM connector_health WHERE connector_name = @connectorName";

    public async Task RecordAsync(ConnectorPollOutcome outcome, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(outcome);
        ArgumentException.ThrowIfNullOrWhiteSpace(outcome.ConnectorName);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        if (outcome.Succeeded)
        {
            command.CommandText = SuccessStatement;
        }
        else
        {
            command.CommandText = FailureStatement;
        }

        command.Parameters.AddWithValue("@connectorName", outcome.ConnectorName);
        command.Parameters.AddWithValue("@attemptedAtUtc", outcome.AttemptedAtUtc);
        command.Parameters.AddWithValue("@statusCode", (object?)outcome.StatusCode ?? DBNull.Value);
        command.Parameters.AddWithValue("@circuitState", CircuitStateFor(outcome.ConnectorName).ToString());
        command.Parameters.AddWithValue("@resumeCursor", (object?)outcome.ResumeCursor ?? DBNull.Value);
        if (outcome.Succeeded)
        {
            command.Parameters.AddWithValue("@fetchedCount", outcome.FetchedCount);
            command.Parameters.AddWithValue("@matchedCount", outcome.MatchedCount);
            command.Parameters.AddWithValue("@unmatchedCount", outcome.UnmatchedCount);
            command.Parameters.AddWithValue("@changedCount", outcome.ChangedCount);
            command.Parameters.AddWithValue("@rejectedCount", outcome.RejectedCount);
        }
        else
        {
            command.Parameters.AddWithValue("@error", (object?)SanitiseError(outcome.Error) ?? DBNull.Value);
        }

        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task RecordInProgressAsync(string connectorName, DateTime attemptedAtUtc, string? resumeCursor, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectorName);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = InProgressStatement;
        command.Parameters.AddWithValue("@connectorName", connectorName);
        command.Parameters.AddWithValue("@attemptedAtUtc", attemptedAtUtc);
        command.Parameters.AddWithValue("@circuitState", CircuitStateFor(connectorName).ToString());
        command.Parameters.AddWithValue("@resumeCursor", (object?)resumeCursor ?? DBNull.Value);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<string?> GetResumeCursorAsync(string connectorName, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectorName);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = SelectResumeCursorStatement;
        command.Parameters.AddWithValue("@connectorName", connectorName);
        object? value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value is string cursor ? cursor : null;
    }

    /// <summary>Removes the query string of every URL, then cuts the text to <see cref="MaximumErrorLength"/> characters.</summary>
    public static string? SanitiseError(string? error)
    {
        if (error is null)
        {
            return null;
        }

        string withoutQueryStrings = QueryStringPattern().Replace(error, string.Empty);
        return withoutQueryStrings.Length <= MaximumErrorLength ? withoutQueryStrings : withoutQueryStrings[..MaximumErrorLength];
    }

    // The orchestrator ruled that a paused connector maps to Open: the CircuitState enum has no Paused value.
    // A pause covers the whole connector, also for the row of one of its further games ("Waxpeer:rust").
    private CircuitState CircuitStateFor(string connectorName) =>
        pauseRegistry.IsPaused(connectorName.Split(':')[0], out _) ? CircuitState.Open : CircuitState.Closed;

    // A query string runs from "?" to the next white space or quote inside a URL that starts with a scheme.
    [GeneratedRegex(@"(?<=\b[a-zA-Z][a-zA-Z0-9+.\-]*://[^\s?""'<>]*)\?[^\s""'<>]*")]
    private static partial Regex QueryStringPattern();
}
