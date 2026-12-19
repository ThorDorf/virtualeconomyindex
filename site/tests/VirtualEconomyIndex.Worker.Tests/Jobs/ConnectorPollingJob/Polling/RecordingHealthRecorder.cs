using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Polling;

/// <summary>
/// Keeps every outcome and every in-progress attempt in memory, and keeps the resume cursor the way
/// <c>connector_health.resume_cursor</c> does: a null cursor leaves the stored one unchanged. The stored cursor starts null.
/// </summary>
public sealed class RecordingHealthRecorder : IConnectorHealthRecorder
{
    public List<ConnectorPollOutcome> Outcomes { get; } = [];

    public List<InProgressAttempt> InProgressAttempts { get; } = [];

    public int ResumeCursorReadCount { get; private set; }

    /// <summary>The cursor <see cref="GetResumeCursorAsync"/> returns.</summary>
    public string? StoredResumeCursor { get; set; }

    public Task RecordAsync(ConnectorPollOutcome outcome, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(outcome);

        Outcomes.Add(outcome);
        StoredResumeCursor = outcome.ResumeCursor ?? StoredResumeCursor;
        return Task.CompletedTask;
    }

    public Task RecordInProgressAsync(string connectorName, DateTime attemptedAtUtc, string? resumeCursor, CancellationToken cancellationToken)
    {
        InProgressAttempts.Add(new InProgressAttempt(connectorName, attemptedAtUtc, resumeCursor));
        StoredResumeCursor = resumeCursor ?? StoredResumeCursor;
        return Task.CompletedTask;
    }

    public Task<string?> GetResumeCursorAsync(string connectorName, CancellationToken cancellationToken)
    {
        ResumeCursorReadCount++;
        return Task.FromResult(StoredResumeCursor);
    }

    /// <summary>One call of <see cref="RecordInProgressAsync"/>.</summary>
    public sealed record InProgressAttempt(string ConnectorName, DateTime AttemptedAtUtc, string? ResumeCursor);
}
