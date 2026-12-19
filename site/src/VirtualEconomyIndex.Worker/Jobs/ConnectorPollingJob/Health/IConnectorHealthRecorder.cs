namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;

/// <summary>Keeps one current <c>connector_health</c> row per connector.</summary>
public interface IConnectorHealthRecorder
{
    /// <summary>Records the outcome of one poll, successful or not.</summary>
    Task RecordAsync(ConnectorPollOutcome outcome, CancellationToken cancellationToken);

    /// <summary>
    /// Records a step of a snapshot prepared in steps that is neither a success nor a failure (decision DATA-9, architecture
    /// section 5.2): sets the attempt time, the circuit state and, when <paramref name="resumeCursor"/> is not null, the
    /// cursor; keeps the last success, status code, failure count, error and counts. A first row has no success and counts 0.
    /// </summary>
    Task RecordInProgressAsync(string connectorName, DateTime attemptedAtUtc, string? resumeCursor, CancellationToken cancellationToken);

    /// <summary>The resume cursor a slow connector continues from, or null when none is stored.</summary>
    Task<string?> GetResumeCursorAsync(string connectorName, CancellationToken cancellationToken);
}
