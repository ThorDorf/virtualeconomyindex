using Microsoft.Extensions.Logging;

namespace VirtualEconomyIndex.Data.Tests.Composition.CacheInvalidation;

/// <summary>Records the level of every log entry written at <c>Warning</c> or above.</summary>
internal sealed class RecordingLoggerProvider : ILoggerProvider, ILogger
{
    public List<LogLevel> Levels { get; } = [];

    public ILogger CreateLogger(string categoryName) => this;

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (logLevel >= LogLevel.Warning)
        {
            Levels.Add(logLevel);
        }
    }

    public void Dispose()
    {
    }
}
