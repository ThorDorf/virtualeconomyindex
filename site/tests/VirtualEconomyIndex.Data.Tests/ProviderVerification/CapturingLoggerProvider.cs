using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace VirtualEconomyIndex.Data.Tests.ProviderVerification;

/// <summary>Keeps every log entry in memory.</summary>
public sealed class CapturingLoggerProvider : ILoggerProvider
{
    public ConcurrentQueue<CapturedLogEntry> Entries { get; } = new();

    public ILogger CreateLogger(string categoryName)
    {
        return new CapturingLogger(categoryName, Entries);
    }

    public void Dispose()
    {
    }

    private sealed class CapturingLogger(string categoryName, ConcurrentQueue<CapturedLogEntry> entries) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            entries.Enqueue(new CapturedLogEntry(categoryName, logLevel, formatter(state, exception), exception));
        }
    }
}
