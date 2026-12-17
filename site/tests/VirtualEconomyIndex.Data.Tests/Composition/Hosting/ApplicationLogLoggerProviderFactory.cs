using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Composition.Hosting;

namespace VirtualEconomyIndex.Data.Tests.Composition.Hosting;

/// <summary>Creates a provider with a fixed clock, as the host registers it.</summary>
public static class ApplicationLogLoggerProviderFactory
{
    public static readonly DateTimeOffset Now = new(2026, 12, 17, 10, 30, 0, TimeSpan.Zero);

    public static ApplicationLogLoggerProvider Create(
        IApplicationLogWriter writer,
        ApplicationLogStatistics statistics,
        int queueCapacity = 1000,
        LogLevel minimumLevel = LogLevel.Warning)
    {
        var options = Options.Create(new ApplicationLogLoggerOptions { QueueCapacity = queueCapacity, MinimumLevel = minimumLevel });
        return new ApplicationLogLoggerProvider(options, writer, statistics, new FakeTimeProvider(Now));
    }
}
