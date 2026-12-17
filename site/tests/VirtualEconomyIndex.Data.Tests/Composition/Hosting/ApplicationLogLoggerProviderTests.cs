using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Data.Composition.Hosting;

namespace VirtualEconomyIndex.Data.Tests.Composition.Hosting;

/// <summary>The <c>application_log</c> logger provider without a database (architecture section 9.7).</summary>
public sealed class ApplicationLogLoggerProviderTests
{
    private const string Category = "VirtualEconomyIndex.Worker.Jobs.ProbeJob";

    [Fact]
    public void An_Information_entry_is_not_queued_and_a_Warning_is()
    {
        var writer = new RecordingApplicationLogWriter();
        var statistics = new ApplicationLogStatistics();
        var provider = ApplicationLogLoggerProviderFactory.Create(writer, statistics);
        var logger = provider.CreateLogger(Category);

        Assert.False(logger.IsEnabled(LogLevel.Information));
        Assert.True(logger.IsEnabled(LogLevel.Warning));
        logger.Write(LogLevel.Information, "Information entry");
        logger.Write(LogLevel.Warning, "Warning entry");
        provider.Dispose();

        var entry = Assert.Single(writer.Entries);
        Assert.Equal("Warning entry", entry.Message);
        Assert.Equal("Warning", entry.Level);
        Assert.Equal(Category, entry.Category);
        Assert.Equal(ApplicationLogLoggerProviderFactory.Now.UtcDateTime, entry.LoggedAtUtc);
        Assert.Equal(1, statistics.WrittenEntryCount);
    }

    [Fact]
    public async Task A_full_queue_drops_the_oldest_entry_and_counts_it()
    {
        var writer = new RecordingApplicationLogWriter(holdFirstWrite: true);
        var statistics = new ApplicationLogStatistics();
        var provider = ApplicationLogLoggerProviderFactory.Create(writer, statistics, queueCapacity: 2);
        var logger = provider.CreateLogger(Category);

        logger.Write(LogLevel.Warning, "first");
        await writer.FirstWriteStarted.WaitAsync(TimeSpan.FromSeconds(10));
        logger.Write(LogLevel.Warning, "second");
        logger.Write(LogLevel.Warning, "third");
        logger.Write(LogLevel.Warning, "fourth");
        Assert.Equal(1, statistics.DroppedEntryCount);
        writer.Release();
        provider.Dispose();

        Assert.Equal(["first", "third", "fourth"], writer.Entries.Select(entry => entry.Message));
        Assert.Equal(3, statistics.WrittenEntryCount);
    }

    [Fact]
    public void A_failed_write_is_counted_and_not_thrown()
    {
        var writer = new RecordingApplicationLogWriter(failEveryWrite: true);
        var statistics = new ApplicationLogStatistics();
        var provider = ApplicationLogLoggerProviderFactory.Create(writer, statistics);
        var logger = provider.CreateLogger(Category);

        logger.Write(LogLevel.Error, "first", new InvalidOperationException("probe"));
        logger.Write(LogLevel.Critical, "second");
        provider.Dispose();

        Assert.Equal(2, statistics.FailedWriteCount);
        Assert.Equal(0, statistics.WrittenEntryCount);
    }

    [Fact]
    public void Dispose_flushes_the_queue()
    {
        var writer = new RecordingApplicationLogWriter(delayPerWrite: TimeSpan.FromMilliseconds(20));
        var statistics = new ApplicationLogStatistics();
        var provider = ApplicationLogLoggerProviderFactory.Create(writer, statistics);
        var logger = provider.CreateLogger(Category);

        for (var index = 0; index < 20; index++)
        {
            logger.Write(LogLevel.Warning, "entry " + index);
        }

        provider.Dispose();

        Assert.Equal(20, writer.Entries.Count);
        Assert.Equal(20, statistics.WrittenEntryCount);
    }

    [Fact]
    public async Task Dispose_gives_up_after_the_flush_timeout()
    {
        var writer = new RecordingApplicationLogWriter(holdFirstWrite: true);
        var statistics = new ApplicationLogStatistics();
        var provider = ApplicationLogLoggerProviderFactory.Create(writer, statistics);
        provider.CreateLogger(Category).Write(LogLevel.Warning, "held");
        await writer.FirstWriteStarted.WaitAsync(TimeSpan.FromSeconds(10));
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        provider.Dispose();

        Assert.InRange(stopwatch.Elapsed, ApplicationLogLoggerProvider.FlushTimeout - TimeSpan.FromMilliseconds(500), ApplicationLogLoggerProvider.FlushTimeout + TimeSpan.FromSeconds(5));
        Assert.Empty(writer.Entries);
    }

    [Theory]
    [InlineData("VirtualEconomyIndex.Data.Composition.Hosting.ApplicationLogLoggerProvider")]
    [InlineData("VirtualEconomyIndex.Data.Composition.Hosting.MySqlApplicationLogWriter")]
    [InlineData("MySqlConnector.MySqlConnection")]
    public void The_provider_does_not_log_its_own_category_or_MySqlConnector(string category)
    {
        var writer = new RecordingApplicationLogWriter();
        var statistics = new ApplicationLogStatistics();
        var provider = ApplicationLogLoggerProviderFactory.Create(writer, statistics);
        var logger = provider.CreateLogger(category);

        logger.Write(LogLevel.Error, "must not be written");
        provider.Dispose();

        Assert.False(logger.IsEnabled(LogLevel.Critical));
        Assert.Empty(writer.Entries);
    }

    [Fact]
    public void Scopes_fill_job_and_connector_columns_and_the_innermost_scope_wins()
    {
        var writer = new RecordingApplicationLogWriter();
        var statistics = new ApplicationLogStatistics();
        var provider = ApplicationLogLoggerProviderFactory.Create(writer, statistics);
        using (var loggerFactory = new LoggerFactory([provider]))
        {
            var logger = loggerFactory.CreateLogger(Category);
            using (logger.BeginScope(new Dictionary<string, object?> { [ApplicationLogScopeNames.JobName] = "OuterJob" }))
            using (logger.BeginScope(new Dictionary<string, object?>
            {
                [ApplicationLogScopeNames.JobName] = "ConnectorPollingJob",
                [ApplicationLogScopeNames.JobRunIdentifier] = 42L,
                [ApplicationLogScopeNames.ConnectorName] = "Skinport",
            }))
            {
                logger.Write(LogLevel.Warning, "inside");
            }

            logger.Write(LogLevel.Warning, "outside");
        }

        provider.Dispose();

        var entries = writer.Entries.ToList();
        Assert.Equal(2, entries.Count);
        Assert.Equal("ConnectorPollingJob", entries[0].JobName);
        Assert.Equal(42L, entries[0].JobRunIdentifier);
        Assert.Equal("Skinport", entries[0].ConnectorName);
        Assert.Null(entries[1].JobName);
        Assert.Null(entries[1].JobRunIdentifier);
        Assert.Null(entries[1].ConnectorName);
    }

    [Fact]
    public void The_exception_and_the_current_trace_are_recorded()
    {
        var writer = new RecordingApplicationLogWriter();
        var statistics = new ApplicationLogStatistics();
        var provider = ApplicationLogLoggerProviderFactory.Create(writer, statistics);
        using var activity = new System.Diagnostics.Activity("probe").Start();

        provider.CreateLogger(Category).Write(LogLevel.Error, "failed", new InvalidOperationException("probe failure"));
        provider.Dispose();

        var entry = Assert.Single(writer.Entries);
        Assert.Contains("probe failure", entry.ExceptionText, StringComparison.Ordinal);
        Assert.Equal(activity.TraceId.ToHexString(), entry.TraceIdentifier);
    }

    [Fact]
    public void Logging_after_dispose_is_ignored()
    {
        var writer = new RecordingApplicationLogWriter();
        var statistics = new ApplicationLogStatistics();
        var provider = ApplicationLogLoggerProviderFactory.Create(writer, statistics);
        var logger = provider.CreateLogger(Category);
        provider.Dispose();

        logger.Write(LogLevel.Error, "after dispose");
        provider.Dispose();

        Assert.Empty(writer.Entries);
    }
}
