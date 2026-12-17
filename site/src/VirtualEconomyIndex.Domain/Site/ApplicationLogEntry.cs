namespace VirtualEconomyIndex.Domain.Site;

/// <summary>
/// Table <c>application_log</c> (data model section 2.6): one warning or error of the application, written by the
/// database logger provider (architecture section 9.7) and shown on <c>/owner/status/</c>.
/// </summary>
public sealed class ApplicationLogEntry
{
    public long Identifier { get; set; }
    public DateTime LoggedAtUtc { get; set; }
    public string Level { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? ExceptionText { get; set; }
    public string? TraceIdentifier { get; set; }
    public string? JobName { get; set; }
    public string? ConnectorName { get; set; }
    public long? JobRunIdentifier { get; set; }
}
