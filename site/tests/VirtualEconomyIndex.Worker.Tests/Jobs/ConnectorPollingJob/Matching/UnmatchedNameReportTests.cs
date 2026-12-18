using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Matching;

public sealed class UnmatchedNameReportTests
{
    [Fact]
    public void Counts_each_distinct_name_once()
    {
        var report = new UnmatchedNameReport(20);

        report.Add("A");
        report.Add("B");
        report.Add("A");
        report.Add("a");

        Assert.Equal(3, report.Count);
        Assert.Equal(["A", "B", "a"], report.Sample);
    }

    [Fact]
    public void Sample_stops_at_the_configured_size_but_the_count_continues()
    {
        var report = new UnmatchedNameReport(20);
        for (var number = 0; number < 30; number++)
        {
            report.Add($"Name {number}");
        }

        Assert.Equal(30, report.Count);
        Assert.Equal(20, report.Sample.Count);
        Assert.Equal("Name 0", report.Sample[0]);
        Assert.Equal("Name 19", report.Sample[19]);
    }

    [Fact]
    public void Default_sample_size_option_is_twenty()
    {
        Assert.Equal(20, new VariantMatchingOptions().UnmatchedNamesLogged);
    }

    [Fact]
    public void Log_writes_one_warning_with_count_and_sample()
    {
        var logger = new RecordingLogger();
        var report = new UnmatchedNameReport(2);
        report.Add("First");
        report.Add("Second");
        report.Add("Third");

        report.Log(logger, "Skinport");

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains("Skinport", entry.Message, StringComparison.Ordinal);
        Assert.Contains("3", entry.Message, StringComparison.Ordinal);
        Assert.Contains("First; Second", entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Third", entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Log_writes_nothing_when_every_name_matched()
    {
        var logger = new RecordingLogger();

        new UnmatchedNameReport(20).Log(logger, "Skinport");

        Assert.Empty(logger.Entries);
    }

    private sealed class RecordingLogger : ILogger
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Entries.Add((logLevel, formatter(state, exception)));
        }
    }
}
