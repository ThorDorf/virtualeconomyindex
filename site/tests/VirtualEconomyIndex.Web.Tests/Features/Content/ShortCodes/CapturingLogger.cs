using Microsoft.Extensions.Logging;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.ShortCodes;

/// <summary>Keeps every log entry so a test can assert the warning of an unresolved code.</summary>
internal sealed class CapturingLogger<TCategory> : ILogger<TCategory>
{
    public List<(LogLevel Level, string Message, Exception? Exception)> Entries { get; } = [];

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        Entries.Add((logLevel, formatter(state, exception), exception));
    }
}
