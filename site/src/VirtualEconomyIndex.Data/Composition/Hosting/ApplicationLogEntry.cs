namespace VirtualEconomyIndex.Data.Composition.Hosting;

/// <summary>One row of <c>application_log</c> (architecture section 9.7), waiting in the queue of <see cref="ApplicationLogLoggerProvider"/>.</summary>
public sealed record ApplicationLogEntry(
    DateTime LoggedAtUtc,
    string Level,
    string Category,
    string Message,
    string? ExceptionText,
    string? TraceIdentifier,
    string? JobName,
    long? JobRunIdentifier,
    string? ConnectorName);
