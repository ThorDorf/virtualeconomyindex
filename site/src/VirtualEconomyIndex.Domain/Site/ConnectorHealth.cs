namespace VirtualEconomyIndex.Domain.Site;

public sealed class ConnectorHealth
{
    public string ConnectorName { get; set; } = string.Empty;
    public DateTime? LastAttemptAtUtc { get; set; }
    public DateTime? LastSuccessAtUtc { get; set; }
    public short? LastStatusCode { get; set; }
    public int ConsecutiveFailureCount { get; set; }
    public string? LastError { get; set; }
    public int LastFetchedCount { get; set; }
    public int LastMatchedCount { get; set; }
    public int LastUnmatchedCount { get; set; }
    public int LastChangedCount { get; set; }
    public int LastRejectedCount { get; set; }
    public CircuitState CircuitState { get; set; }
    public string? ResumeCursor { get; set; }
}
