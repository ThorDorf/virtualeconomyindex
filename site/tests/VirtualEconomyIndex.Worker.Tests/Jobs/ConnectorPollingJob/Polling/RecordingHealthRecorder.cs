using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Polling;

/// <summary>Keeps every outcome in memory and returns a fixed resume cursor.</summary>
public sealed class RecordingHealthRecorder : IConnectorHealthRecorder
{
    public List<ConnectorPollOutcome> Outcomes { get; } = [];

    public int ResumeCursorReadCount { get; private set; }

    public Task RecordAsync(ConnectorPollOutcome outcome, CancellationToken cancellationToken)
    {
        Outcomes.Add(outcome);
        return Task.CompletedTask;
    }

    public Task<string?> GetResumeCursorAsync(string connectorName, CancellationToken cancellationToken)
    {
        ResumeCursorReadCount++;
        return Task.FromResult<string?>(null);
    }
}
