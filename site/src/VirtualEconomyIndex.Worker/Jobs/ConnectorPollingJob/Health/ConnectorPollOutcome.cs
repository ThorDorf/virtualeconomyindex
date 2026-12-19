namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;

/// <summary>The result of one poll of one connector, as <c>connector_health</c> stores it (data model section 2.6).</summary>
public sealed record ConnectorPollOutcome(
    string ConnectorName,
    DateTime AttemptedAtUtc,
    bool Succeeded,
    int? StatusCode,
    string? Error,
    int FetchedCount,
    int MatchedCount,
    int UnmatchedCount,
    int ChangedCount,
    int RejectedCount,
    string? ResumeCursor);
