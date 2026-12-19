using Microsoft.Extensions.Logging;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlerLogging;

/// <summary>Keeps every entry written to it, with its level and its structured values.</summary>
public sealed class CapturingCrawlerLogger<T> : ILogger<T>
{
    public List<CapturedEntry> Entries { get; } = [];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        var values = state as IReadOnlyList<KeyValuePair<string, object?>> ?? [];
        Entries.Add(new CapturedEntry(logLevel, values.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal)));
    }

    public sealed record CapturedEntry(LogLevel Level, IReadOnlyDictionary<string, object?> Values);
}
