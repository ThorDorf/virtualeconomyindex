using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.Logging;

namespace VirtualEconomyIndex.Data.Composition.Hosting;

/// <summary>The logger of one category; turns an entry into an <see cref="ApplicationLogEntry"/> and queues it.</summary>
internal sealed class ApplicationLogLogger(ApplicationLogLoggerProvider provider, string categoryName) : ILogger
{
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull
    {
        return provider.ScopeProvider?.Push(state);
    }

    public bool IsEnabled(LogLevel logLevel) => provider.IsEnabled(logLevel);

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel))
        {
            return;
        }

        try
        {
            var message = formatter(state, exception);
            var scopeValues = new ScopeValues();
            provider.ScopeProvider?.ForEachScope(
                static (scope, values) => values.Read(scope),
                scopeValues);

            provider.Enqueue(new ApplicationLogEntry(
                provider.GetUtcNow(),
                logLevel.ToString(),
                categoryName,
                message,
                exception?.ToString(),
                Activity.Current?.TraceId.ToHexString(),
                scopeValues.JobName,
                scopeValues.JobRunIdentifier,
                scopeValues.ConnectorName));
        }
#pragma warning disable CA1031 // A logger never throws into the code that logs (architecture section 9.7).
        catch (Exception)
#pragma warning restore CA1031
        {
            // A failing formatter or scope must not break the caller.
        }
    }

    private sealed class ScopeValues
    {
        public string? JobName { get; private set; }

        public long? JobRunIdentifier { get; private set; }

        public string? ConnectorName { get; private set; }

        public void Read(object? scope)
        {
            if (scope is not IEnumerable<KeyValuePair<string, object?>> pairs)
            {
                return;
            }

            foreach (var pair in pairs)
            {
                switch (pair.Key)
                {
                    case ApplicationLogScopeNames.JobName:
                        JobName = Convert.ToString(pair.Value, CultureInfo.InvariantCulture);
                        break;
                    case ApplicationLogScopeNames.JobRunIdentifier:
                        JobRunIdentifier = ReadIdentifier(pair.Value);
                        break;
                    case ApplicationLogScopeNames.ConnectorName:
                        ConnectorName = Convert.ToString(pair.Value, CultureInfo.InvariantCulture);
                        break;
                    default:
                        break;
                }
            }
        }

        private static long? ReadIdentifier(object? value)
        {
            return value switch
            {
                null => null,
                long identifier => identifier,
                int identifier => identifier,
                string text when long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var identifier) => identifier,
                _ => null,
            };
        }
    }
}
