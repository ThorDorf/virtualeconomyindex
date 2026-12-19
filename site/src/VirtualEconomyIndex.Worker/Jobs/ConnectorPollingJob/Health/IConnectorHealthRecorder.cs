namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;

/// <summary>Keeps one current <c>connector_health</c> row per connector.</summary>
public interface IConnectorHealthRecorder
{
    /// <summary>Records the outcome of one poll, successful or not.</summary>
    Task RecordAsync(ConnectorPollOutcome outcome, CancellationToken cancellationToken);

    /// <summary>The resume cursor a slow connector continues from, or null when none is stored.</summary>
    Task<string?> GetResumeCursorAsync(string connectorName, CancellationToken cancellationToken);
}
