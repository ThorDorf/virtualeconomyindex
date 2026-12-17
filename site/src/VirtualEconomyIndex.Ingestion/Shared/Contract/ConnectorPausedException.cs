namespace VirtualEconomyIndex.Ingestion.Shared;

public sealed class ConnectorPausedException(string connectorName, DateTime resumeAtUtc, int? statusCode)
    : Exception($"Connector {connectorName} is paused until {resumeAtUtc:O} (HTTP status {statusCode?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "none"}).")
{
    public string ConnectorName { get; } = connectorName;

    public DateTime ResumeAtUtc { get; } = resumeAtUtc;

    public int? StatusCode { get; } = statusCode;
}
