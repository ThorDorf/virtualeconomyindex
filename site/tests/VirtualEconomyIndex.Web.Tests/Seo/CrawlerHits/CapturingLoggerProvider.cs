using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlerHits;

/// <summary>Keeps every entry of every category: level, formatted message, structured values and exception text.</summary>
public sealed class CapturingLoggerProvider : ILoggerProvider
{
    public ConcurrentQueue<CapturedLogEntry> Entries { get; } = new();

    public ILogger CreateLogger(string categoryName) => new CapturingLogger(this);

    public void Dispose()
    {
    }

    public sealed record CapturedLogEntry(LogLevel Level, string Message, IReadOnlyDictionary<string, object?> Values, string? ExceptionText)
    {
        public string AllText =>
            string.Join(" | ", new[] { Message, ExceptionText ?? string.Empty }.Concat(Values.Select(pair => $"{pair.Key}={pair.Value}")));
    }

    private sealed class CapturingLogger(CapturingLoggerProvider provider) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var values = state as IReadOnlyList<KeyValuePair<string, object?>> ?? [];
            provider.Entries.Enqueue(new CapturedLogEntry(
                logLevel,
                formatter(state, exception),
                values.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal),
                exception?.ToString()));
        }
    }
}
