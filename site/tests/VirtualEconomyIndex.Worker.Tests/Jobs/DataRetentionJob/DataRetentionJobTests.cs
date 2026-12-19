using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Worker.Jobs.DataRetentionJob;
using VirtualEconomyIndex.Worker.Scheduling;
using DataRetentionJobUnderTest = VirtualEconomyIndex.Worker.Jobs.DataRetentionJob.DataRetentionJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.DataRetentionJob;

/// <summary>ING-026 step 4: the job's batching, budget, resume and failure handling, without a database.</summary>
public sealed class DataRetentionJobTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 3, 30, 0, DateTimeKind.Utc);

    private readonly FakeTimeProvider timeProvider = new(new DateTimeOffset(Now));

    private static JobStepContext Context(string? savedState, DateTime deadlineUtc)
    {
        return new JobStepContext(1, Now, deadlineUtc, Now, null, savedState);
    }

    private DataRetentionJobUnderTest CreateJob(int batchSize, params IRetentionRule[] rules)
    {
        return new DataRetentionJobUnderTest(
            rules,
            Options.Create(new DataRetentionJobOptions { DeleteBatchSize = batchSize }),
            timeProvider,
            NullLogger<DataRetentionJobUnderTest>.Instance);
    }

    [Fact]
    public async Task ABatchSizeOfTwoDeletesFiveRowsInThreeCalls()
    {
        var rule = new ScriptedRetentionRule("job_runs", 5);
        var job = CreateJob(2, rule);

        var result = await job.RunStepAsync(Context(null, Now.AddSeconds(45)), CancellationToken.None);

        Assert.True(result.IsComplete);
        Assert.Equal(3, rule.CallCount);
        Assert.Equal(0, rule.RemainingRowCount);
        Assert.Equal(5, result.ProcessedCount);
        Assert.Equal(0, result.FailedCount);
    }

    [Fact]
    public async Task ATableWithNothingToDeleteIsAskedOnce()
    {
        var rule = new ScriptedRetentionRule("job_runs", 0);

        var result = await CreateJob(2, rule).RunStepAsync(Context(null, Now.AddSeconds(45)), CancellationToken.None);

        Assert.True(result.IsComplete);
        Assert.Equal(1, rule.CallCount);
    }

    [Fact]
    public async Task AThrowingRuleDoesNotStopTheNextAndIsCounted()
    {
        var failing = new ScriptedRetentionRule("alert_events", 0, throws: true);
        var next = new ScriptedRetentionRule("job_runs", 3);

        var result = await CreateJob(10, failing, next).RunStepAsync(Context(null, Now.AddSeconds(45)), CancellationToken.None);

        Assert.True(result.IsComplete);
        Assert.Equal(1, result.FailedCount);
        Assert.Equal(3, result.ProcessedCount);
        Assert.Equal(0, next.RemainingRowCount);
        Assert.Contains("alert_events", result.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WhenTheBudgetIsUsedUpTheStepSavesItsRuleAndTheNextStepResumesThere()
    {
        var first = new ScriptedRetentionRule("alert_events", 3);
        var second = new ScriptedRetentionRule("job_runs", 6, onCall: () => timeProvider.Advance(TimeSpan.FromSeconds(30)));
        var third = new ScriptedRetentionRule("notification_outbox", 1);
        var job = CreateJob(2, first, second, third);

        var firstStep = await job.RunStepAsync(Context(null, Now.AddSeconds(45)), CancellationToken.None);

        Assert.False(firstStep.IsComplete);
        Assert.NotNull(firstStep.SavedState);
        Assert.Contains("job_runs", firstStep.SavedState, StringComparison.Ordinal);
        Assert.Equal(0, first.RemainingRowCount);
        Assert.Equal(2, second.RemainingRowCount);
        Assert.Equal(1, third.RemainingRowCount);
        var firstCallCount = first.CallCount;

        var secondStep = await job.RunStepAsync(Context(firstStep.SavedState, timeProvider.GetUtcNow().UtcDateTime.AddSeconds(300)), CancellationToken.None);

        Assert.True(secondStep.IsComplete);
        Assert.Equal(firstCallCount, first.CallCount);
        Assert.Equal(0, second.RemainingRowCount);
        Assert.Equal(0, third.RemainingRowCount);
        Assert.Contains("10 rows", secondStep.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnUnknownSavedTableStartsAgainFromTheFirstRule()
    {
        var rule = new ScriptedRetentionRule("job_runs", 1);
        var state = new DataRetentionJobStateForTests("removed_table").ToJson();

        var result = await CreateJob(10, rule).RunStepAsync(Context(state, Now.AddSeconds(45)), CancellationToken.None);

        Assert.True(result.IsComplete);
        Assert.Equal(1, rule.CallCount);
    }

    [Fact]
    public async Task ACancelledStepIsNotCountedAsAFailedRule()
    {
        using var source = new CancellationTokenSource();
        var rule = new ScriptedRetentionRule("job_runs", 1);
        var cancelling = new CancellingRule(source);

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => CreateJob(10, cancelling, rule).RunStepAsync(Context(null, Now.AddSeconds(45)), source.Token));
    }

    private sealed class CancellingRule(CancellationTokenSource source) : IRetentionRule
    {
        public string TableName => "alert_events";

        public Task<int> DeleteBatchAsync(DateTime nowUtc, int batchSize, CancellationToken cancellationToken)
        {
            source.Cancel();
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(0);
        }
    }

    private sealed record DataRetentionJobStateForTests(string TableName)
    {
        public string ToJson()
        {
            return System.Text.Json.JsonSerializer.Serialize(new { RuleIndex = 3, TableName });
        }
    }
}
