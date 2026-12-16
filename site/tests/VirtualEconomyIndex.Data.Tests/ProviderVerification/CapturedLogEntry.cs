using Microsoft.Extensions.Logging;

namespace VirtualEconomyIndex.Data.Tests.ProviderVerification;

public sealed record CapturedLogEntry(string CategoryName, LogLevel Level, string Message, Exception? Exception);
