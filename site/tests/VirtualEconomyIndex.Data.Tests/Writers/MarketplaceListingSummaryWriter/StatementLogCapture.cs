using Microsoft.Extensions.Logging;

namespace VirtualEconomyIndex.Data.Tests.Writers.MarketplaceListingSummaryWriter;

/// <summary>A logger factory provider that keeps the structured values of every entry, so a test can read <c>StatementCount</c>.</summary>
internal sealed class StatementLogCapture(List<(LogLevel Level, IReadOnlyDictionary<string, object?> Values)> entries) : ILoggerProvider
{

    public ILogger CreateLogger(string categoryName)
    {
        return new CapturingLogger(entries);
    }

    public void Dispose()
    {
    }

    private sealed class CapturingLogger(List<(LogLevel Level, IReadOnlyDictionary<string, object?> Values)> entries) : ILogger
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
            var values = new Dictionary<string, object?>();
            if (state is IEnumerable<KeyValuePair<string, object?>> pairs)
            {
                foreach (var pair in pairs)
                {
                    values[pair.Key] = pair.Value;
                }
            }

            entries.Add((logLevel, values));
        }
    }
}
