using Microsoft.Extensions.Logging;

namespace VirtualEconomyIndex.Data.Tests.Composition.Hosting;

/// <summary>Writes one plain entry through <see cref="ILogger.Log{TState}"/>, the call every logging extension ends in.</summary>
public static class LoggerWriting
{
    public static void Write(this ILogger logger, LogLevel level, string message, Exception? exception = null)
    {
        logger.Log(level, new EventId(0), message, exception, static (state, _) => state);
    }
}
