using Microsoft.Extensions.Logging;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

public sealed record CapturedLogEntry(string Category, LogLevel Level, string Message, Exception? Exception, IReadOnlyDictionary<string, object?> Scope);
