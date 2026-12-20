namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

/// <summary>One <c>connector_health</c> row.</summary>
public sealed record ConnectorStatusRow(
    string ConnectorName,
    DateTime? LastAttemptAtUtc,
    DateTime? LastSuccessAtUtc,
    int? LastStatusCode,
    int ConsecutiveFailureCount,
    string? LastError,
    int LastFetchedCount,
    int LastMatchedCount,
    int LastChangedCount,
    int LastRejectedCount,
    string CircuitState);
