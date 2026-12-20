using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob;
using VirtualEconomyIndex.Worker.Scheduling;
using VirtualEconomyIndex.Worker.Tests.Scheduling.Running;
using Job = VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob.DataQualityMonitorJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.DataQualityMonitorJob;

/// <summary>The job around its checks: findings are logged, counts are returned, a throwing check does not stop the others.</summary>
[Collection(DataQualityMetricsSerialization.Name)]
public sealed class DataQualityMonitorJobTests : IDisposable
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly JobStepContext Context = new(1, Now, Now.AddSeconds(45), Now, null, null);

    private readonly CapturingLoggerProvider logs = new();

    public void Dispose() => logs.Dispose();

    [Fact]
    public async Task Every_finding_is_logged_at_its_severity_and_the_counts_are_returned()
    {
        var job = CreateJob(
            new FixedCheck("A", [Finding("A", "one", LogLevel.Warning, 1), Finding("A", "two", LogLevel.Critical, 2)]),
            new FixedCheck("B", [Finding("B", "three", LogLevel.Critical, 3)]),
            new FixedCheck("C", []));

        var result = await job.RunStepAsync(Context, CancellationToken.None);

        Assert.True(result.IsComplete);
        Assert.Equal(3, result.ProcessedCount);
        Assert.Equal(2, result.FailedCount);
        var findingEntries = logs.Entries.Where(entry => entry.Message.StartsWith("Data quality ", StringComparison.Ordinal) && !entry.Message.StartsWith("Data quality run", StringComparison.Ordinal)).ToList();
        Assert.Equal(3, findingEntries.Count);
        Assert.Contains(findingEntries, entry => entry.Level == LogLevel.Warning && entry.Message.Contains("A for one", StringComparison.Ordinal));
        Assert.Equal(2, findingEntries.Count(entry => entry.Level == LogLevel.Critical));
    }

    [Fact]
    public async Task A_check_that_throws_is_logged_and_the_other_checks_still_run()
    {
        var job = CreateJob(
            new ThrowingCheck("Broken"),
            new FixedCheck("Fine", [Finding("Fine", "x", LogLevel.Critical, 1)]));

        var result = await job.RunStepAsync(Context, CancellationToken.None);

        Assert.True(result.IsComplete);
        Assert.Equal(1, result.ProcessedCount);
        Assert.Equal(1, result.FailedCount);
        var error = Assert.Single(logs.Entries, entry => entry.Level == LogLevel.Error);
        Assert.IsType<InvalidOperationException>(error.Exception);
        Assert.Contains("Broken", error.Message, StringComparison.Ordinal);
        Assert.Contains(logs.Entries, entry => entry.Level == LogLevel.Critical);
    }

    [Fact]
    public async Task Cancellation_is_not_swallowed()
    {
        var job = CreateJob(new CancellingCheck());
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => job.RunStepAsync(Context, source.Token));
    }

    [Fact]
    public void The_job_is_named_after_its_class()
    {
        Assert.Equal("DataQualityMonitorJob", CreateJob().Name);
    }

    private Job CreateJob(params IDataQualityCheck[] checks)
    {
        var factory = LoggerFactory.Create(builder => builder.AddProvider(logs).SetMinimumLevel(LogLevel.Trace));
        return new Job(checks, new Microsoft.Extensions.Time.Testing.FakeTimeProvider(Now), factory.CreateLogger<Job>());
    }

    private static DataQualityFinding Finding(string check, string subject, LogLevel severity, decimal value) =>
        new(check, subject, severity, "message", value);

    private sealed class FixedCheck(string name, IReadOnlyList<DataQualityFinding> findings) : IDataQualityCheck
    {
        public string CheckName => name;

        public Task<IReadOnlyList<DataQualityFinding>> RunAsync(DateTime nowUtc, CancellationToken cancellationToken) => Task.FromResult(findings);
    }

    private sealed class ThrowingCheck(string name) : IDataQualityCheck
    {
        public string CheckName => name;

        public Task<IReadOnlyList<DataQualityFinding>> RunAsync(DateTime nowUtc, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("boom");
    }

    private sealed class CancellingCheck : IDataQualityCheck
    {
        public string CheckName => "Cancelling";

        public Task<IReadOnlyList<DataQualityFinding>> RunAsync(DateTime nowUtc, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<IReadOnlyList<DataQualityFinding>>([]);
        }
    }
}
