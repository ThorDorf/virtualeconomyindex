using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Data.Composition.Hosting;
using VirtualEconomyIndex.Data.Composition.Jobs;
using VirtualEconomyIndex.Worker.Scheduling;
using VirtualEconomyIndex.Worker.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

/// <summary>The rules of one <c>/jobs/run</c> call (architecture section 4.1 steps 3 to 7) on in-memory stores.</summary>
public sealed class JobRunnerTests
{
    [Fact]
    public async Task A_step_that_completes_is_recorded_and_completes_the_run()
    {
        var job = ScriptedJob.Completing("AlphaJob");
        await using var harness = new JobRunnerHarness([job]);

        var report = await harness.Runner.RunCallAsync(null, CancellationToken.None);

        Assert.Equal(JobRunCallOutcome.Completed, report.Outcome);
        var step = Assert.Single(report.Steps);
        Assert.Equal("AlphaJob Succeeded processed=1 failed=0 remaining=unknown milliseconds=0", step.ToLine());
        var row = Assert.Single(harness.Recorder.Rows);
        Assert.Equal(JobRunStatusNames.Succeeded, row.Status);
        Assert.Equal("done", row.Summary);
        var state = harness.Store.Find("AlphaJob")!;
        Assert.False(state.HasPendingWork);
        Assert.Null(state.SavedState);
        Assert.Equal(harness.NowUtc, state.LastCompletedRunStartedAtUtc);
        Assert.Equal(harness.NowUtc, state.LastCompletedAtUtc);
        Assert.Null(Assert.Single(job.Contexts).SavedState);
        Assert.Equal(1, harness.Lock.AcquiredCount);
        Assert.False(harness.Lock.IsHeld);
        Assert.NotNull(harness.Store.Find(JobStateRecord.JobRunEndpointName));
    }

    [Fact]
    public async Task A_step_that_continues_saves_its_state_and_runs_again_with_it_in_the_same_call()
    {
        var job = new ScriptedJob("BackfillJob", (context, _) => Task.FromResult(context.SavedState is null
            ? JobStepResult.Continue("page=2", 10, 0, 90, "first page")
            : JobStepResult.Completed(90, 0, "rest")));
        await using var harness = new JobRunnerHarness([job]);

        var report = await harness.Runner.RunCallAsync(null, CancellationToken.None);

        Assert.Equal(2, report.Steps.Count);
        Assert.Equal(2, job.Contexts.Count);
        Assert.Null(job.Contexts[0].SavedState);
        Assert.Equal("page=2", job.Contexts[1].SavedState);
        Assert.Equal(job.Contexts[0].RunStartedAtUtc, job.Contexts[1].RunStartedAtUtc);
        Assert.Equal(2, harness.Recorder.Rows.Count(row => row.Status == JobRunStatusNames.Succeeded));
        Assert.False(harness.Store.Find("BackfillJob")!.HasPendingWork);
    }

    [Fact]
    public async Task A_long_download_lets_the_other_prices_and_the_other_jobs_go_first()
    {
        var order = new List<string>();
        var download = new ScriptedJob("ConnectorPollingJob:Alpha", (context, _) =>
        {
            order.Add("download");
            return Task.FromResult(context.SavedState is null ? JobStepResult.Continue("set=2", 1, 0, 1, "first sets") : JobStepResult.Completed(1, 0, "rest"));
        });
        var prices = new ScriptedJob("ReferencePriceJob", (_, _) =>
        {
            order.Add("prices");
            return Task.FromResult(JobStepResult.Completed(1, 0, "done"));
        });
        var other = new ScriptedJob("OtherJob", (_, _) =>
        {
            order.Add("other");
            return Task.FromResult(JobStepResult.Completed(1, 0, "done"));
        });
        var last = new ScriptedJob("HistoryImportJob", (_, _) =>
        {
            order.Add("history");
            return Task.FromResult(JobStepResult.Completed(1, 0, "done"));
        });
        await using var harness = new JobRunnerHarness(
            [download, last, other, prices],
            new Dictionary<string, string?> { ["Jobs:FirstJobs:0"] = "ConnectorPollingJob:*", ["Jobs:FirstJobs:1"] = "ReferencePriceJob", ["Jobs:LastJobs:0"] = "HistoryImportJob" });

        await harness.Runner.RunCallAsync(null, CancellationToken.None);

        Assert.Equal(["download", "prices", "other", "download", "history"], order);
    }

    [Fact]
    public async Task A_continued_run_that_is_cut_by_the_budget_keeps_its_state_for_the_next_call()
    {
        var harnessHolder = new List<JobRunnerHarness>();
        var job = new ScriptedJob("BackfillJob", (_, _) =>
        {
            harnessHolder[0].TimeProvider.Advance(TimeSpan.FromSeconds(36));
            return Task.FromResult(JobStepResult.Continue("page=2", 10, 0, 90, "first page"));
        });
        await using var harness = new JobRunnerHarness([job]);
        harnessHolder.Add(harness);

        var report = await harness.Runner.RunCallAsync(null, CancellationToken.None);

        Assert.Single(report.Steps);
        Assert.Equal(1, report.StillDueCount);
        var state = harness.Store.Find("BackfillJob")!;
        Assert.True(state.HasPendingWork);
        Assert.Equal("page=2", state.SavedState);
        Assert.Equal(90, state.RemainingCount);
        Assert.Equal(JobRunnerHarness.StartTime.UtcDateTime, state.CurrentRunStartedAtUtc);
    }

    [Fact]
    public async Task No_step_starts_with_less_than_MinimumStepSeconds_of_the_budget_left()
    {
        var harnessHolder = new List<JobRunnerHarness>();
        var slow = new ScriptedJob("AlphaJob", (_, _) =>
        {
            harnessHolder[0].TimeProvider.Advance(TimeSpan.FromSeconds(36));
            return Task.FromResult(JobStepResult.Completed(1, 0, "slow"));
        });
        var waiting = ScriptedJob.Completing("BravoJob");
        await using var harness = new JobRunnerHarness([slow, waiting]);
        harnessHolder.Add(harness);

        var report = await harness.Runner.RunCallAsync(null, CancellationToken.None);

        Assert.Single(report.Steps);
        Assert.Empty(waiting.Contexts);
        Assert.Equal(1, report.StillDueCount);
        Assert.EndsWith("still-due=1\n", report.ToText(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(600, 600, 45)]
    [InlineData(20, 600, 20)]
    [InlineData(600, 30, 30)]
    public async Task DeadlineUtc_is_the_earliest_of_the_budget_end_the_job_timeout_and_the_step_length(int timeoutSeconds, int stepSeconds, int expectedSeconds)
    {
        var job = ScriptedJob.Completing("AlphaJob");
        await using var harness = new JobRunnerHarness(
            [job],
            new Dictionary<string, string?>
            {
                ["Jobs:AlphaJob:TimeoutSeconds"] = timeoutSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["Jobs:StepSeconds"] = stepSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture),
            });

        await harness.Runner.RunCallAsync(null, CancellationToken.None);

        var context = Assert.Single(job.Contexts);
        Assert.Equal(context.StepStartedAtUtc.AddSeconds(expectedSeconds), context.DeadlineUtc);
    }

    [Fact]
    public async Task A_step_that_overruns_its_deadline_by_5_seconds_is_cancelled_and_recorded_failed()
    {
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var job = new ScriptedJob("SlowJob", async (_, cancellationToken) =>
        {
            started.SetResult(cancellationToken);
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return JobStepResult.Completed(1, 0, "never");
        });
        await using var harness = new JobRunnerHarness([job]);

        var call = harness.Runner.RunCallAsync(null, CancellationToken.None);
        var stepToken = await started.Task;
        harness.TimeProvider.Advance(TimeSpan.FromSeconds(49.9));
        Assert.False(stepToken.IsCancellationRequested);
        harness.TimeProvider.Advance(TimeSpan.FromSeconds(0.1));
        var report = await call;

        Assert.True(stepToken.IsCancellationRequested);
        var step = Assert.Single(report.Steps);
        Assert.Equal(JobRunStatusNames.Failed, step.Status);
        var row = Assert.Single(harness.Recorder.Rows);
        Assert.Equal(JobRunStatusNames.Failed, row.Status);
        Assert.Contains("cancelled 5 seconds after its latest end", row.Summary, StringComparison.Ordinal);
        Assert.NotNull(row.ErrorText);
    }

    [Fact]
    public async Task A_failure_keeps_the_saved_state_and_is_not_retried_in_the_same_call()
    {
        var job = ScriptedJob.Failing("BrokenJob");
        await using var harness = new JobRunnerHarness([job]);
        harness.Store.Seed(JobStateRecord.CreateNew("BrokenJob", harness.NowUtc.AddHours(-1)) with
        {
            HasPendingWork = true,
            SavedState = "cursor=5",
            CurrentRunStartedAtUtc = harness.NowUtc.AddMinutes(-10),
            LastStepFinishedAtUtc = harness.NowUtc.AddMinutes(-5),
        });

        var report = await harness.Runner.RunCallAsync(null, CancellationToken.None);

        Assert.Single(report.Steps);
        Assert.Single(job.Contexts);
        Assert.Equal("cursor=5", job.Contexts[0].SavedState);
        Assert.Equal(0, report.StillDueCount);
        var state = harness.Store.Find("BrokenJob")!;
        Assert.Equal("cursor=5", state.SavedState);
        Assert.True(state.HasPendingWork);
        Assert.Equal(1, state.ConsecutiveFailureCount);
        Assert.Equal("the step broke", state.LastSummary);
        var row = Assert.Single(harness.Recorder.Rows);
        Assert.Equal(JobRunStatusNames.Failed, row.Status);
        Assert.Contains("InvalidOperationException", row.ErrorText, StringComparison.Ordinal);
        var logged = Assert.Single(harness.RunnerLogs, entry => entry.Level >= LogLevel.Error);
        Assert.Equal(LogLevel.Error, logged.Level);
        Assert.Equal("BrokenJob", logged.Scope[ApplicationLogScopeNames.JobName]);
        Assert.Equal(row.Identifier, logged.Scope[ApplicationLogScopeNames.JobRunIdentifier]);
    }

    [Fact]
    public async Task A_job_that_never_completed_and_uses_up_its_calls_does_not_keep_the_others_waiting()
    {
        var harnessHolder = new List<JobRunnerHarness>();
        var broken = new ScriptedJob("AlphaJob", (_, _) =>
        {
            harnessHolder[0].TimeProvider.Advance(TimeSpan.FromSeconds(44));
            throw new InvalidOperationException("the source is broken");
        });
        var prices = ScriptedJob.Completing("PriceJob");
        await using var harness = new JobRunnerHarness([broken, prices]);
        harnessHolder.Add(harness);
        harness.Store.Seed(JobStateRecord.CreateNew("AlphaJob", harness.NowUtc.AddHours(-1)));
        harness.Store.Seed(JobStateRecord.CreateNew("PriceJob", harness.NowUtc.AddDays(-1)) with { LastCompletedRunStartedAtUtc = harness.NowUtc.AddSeconds(-90) });

        await harness.Runner.RunCallAsync(null, CancellationToken.None);
        Assert.Empty(prices.Contexts);

        await harness.Runner.RunCallAsync(null, CancellationToken.None);

        Assert.Single(prices.Contexts);
        Assert.Equal(2, broken.Contexts.Count);
    }

    [Fact]
    public async Task A_long_step_waits_for_a_call_with_enough_time_and_the_jobs_after_it_still_run()
    {
        var harnessHolder = new List<JobRunnerHarness>();
        var first = new ScriptedJob("AlphaJob", (_, _) =>
        {
            harnessHolder[0].TimeProvider.Advance(TimeSpan.FromSeconds(70));
            return Task.FromResult(JobStepResult.Completed(1, 0, "done"));
        });
        var catalogue = ScriptedJob.Completing("BravoJob");
        var last = ScriptedJob.Completing("CharlieJob");
        await using var harness = new JobRunnerHarness(
            [first, catalogue, last],
            new Dictionary<string, string?> { ["Jobs:StepBudgetSeconds"] = "100", ["Jobs:BravoJob:TimeoutSeconds"] = "120", ["Jobs:AlphaJob:IntervalSeconds"] = "3600" });
        harnessHolder.Add(harness);

        var report = await harness.Runner.RunCallAsync(null, CancellationToken.None);

        Assert.Equal(["AlphaJob", "CharlieJob"], report.Steps.Select(step => step.JobName));
        Assert.Equal(1, report.StillDueCount);

        await harness.Runner.RunCallAsync(null, CancellationToken.None);
        Assert.Single(catalogue.Contexts);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_step_that_never_ends_is_left_behind_and_frees_the_lock(bool blocksItsThread)
    {
        using var end = new ManualResetEventSlim();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var ended = new TaskCompletionSource<JobStepResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var stuck = new ScriptedJob("StuckJob", (_, _) =>
        {
            started.TrySetResult();
            if (blocksItsThread)
            {
                end.Wait(CancellationToken.None);
            }

            return ended.Task;
        });
        await using var harness = new JobRunnerHarness([stuck]);

        var call = harness.Runner.RunCallAsync(null, CancellationToken.None);
        await started.Task;
        while (!call.IsCompleted)
        {
            harness.TimeProvider.Advance(TimeSpan.FromSeconds(5));
            await Task.Delay(5);
        }

        var report = await call;
        Assert.Equal(JobRunStatusNames.Failed, Assert.Single(report.Steps).Status);
        Assert.False(harness.Lock.IsHeld);
        Assert.NotNull(harness.Activity.Current.LastStepFinishedAtUtc);
        Assert.Null(harness.Activity.Current.RunningJob);
        Assert.Contains("did not end after it was cancelled", Assert.Single(harness.Recorder.Rows).Summary, StringComparison.Ordinal);

        // It still runs, so the job starts no second step.
        await harness.Runner.RunCallAsync(null, CancellationToken.None);
        Assert.Single(stuck.Contexts);

        end.Set();
        ended.SetResult(JobStepResult.Completed(1, 0, "late"));
        while (stuck.Contexts.Count == 1)
        {
            await Task.Delay(5);
            await harness.Runner.RunCallAsync(null, CancellationToken.None);
        }
    }

    [Fact]
    public async Task A_handler_that_never_ends_is_left_behind_and_frees_the_lock()
    {
        await using var harness = new JobRunnerHarness([ScriptedJob.Completing("AlphaJob")], handlers: [new EndlessHandler()]);

        var call = harness.Runner.RunCallAsync(null, CancellationToken.None);
        while (!call.IsCompleted)
        {
            harness.TimeProvider.Advance(TimeSpan.FromSeconds(5));
            await Task.Delay(5);
        }

        Assert.Equal(JobRunStatusNames.Succeeded, Assert.Single((await call).Steps).Status);
        Assert.False(harness.Lock.IsHeld);
    }

    [Fact]
    public async Task The_activity_names_the_running_step_and_the_call_that_found_the_lock_held()
    {
        var seen = new List<JobCallActivity.Snapshot>();
        var harnessHolder = new List<JobRunnerHarness>();
        var alpha = new ScriptedJob("AlphaJob", (_, _) =>
        {
            seen.Add(harnessHolder[0].Activity.Current);
            return Task.FromResult(JobStepResult.Completed(1, 0, "done"));
        });
        await using var harness = new JobRunnerHarness([alpha]);
        harnessHolder.Add(harness);
        Assert.Null(harness.Activity.Current.LastCallAtUtc);

        await harness.Runner.RunCallAsync(null, CancellationToken.None);

        Assert.Equal("AlphaJob", Assert.Single(seen).RunningJob);
        Assert.Null(harness.Activity.Current.RunningJob);
        Assert.Null(harness.Activity.Current.LastLockHeldAtUtc);

        await using (await harness.Lock.TryAcquireAsync(CancellationToken.None))
        {
            await harness.Runner.RunCallAsync(null, CancellationToken.None);
        }

        Assert.NotNull(harness.Activity.Current.LastLockHeldAtUtc);
    }

    private sealed class EndlessHandler : IJobStepCompletedHandler
    {
        public Task OnStepCompletedAsync(JobStepCompletion completion, CancellationToken cancellationToken) => new TaskCompletionSource().Task;
    }

    [Fact]
    public async Task The_third_failure_in_a_row_is_logged_critical()
    {
        await using var harness = new JobRunnerHarness([ScriptedJob.Failing("BrokenJob")]);
        harness.Store.Seed(JobStateRecord.CreateNew("BrokenJob", harness.NowUtc.AddHours(-1)) with { ConsecutiveFailureCount = 2 });

        await harness.Runner.RunCallAsync(null, CancellationToken.None);

        Assert.Equal(3, harness.Store.Find("BrokenJob")!.ConsecutiveFailureCount);
        Assert.Contains(harness.RunnerLogs, entry => entry.Level == LogLevel.Critical);
    }

    [Fact]
    public async Task Due_jobs_run_pending_work_and_oldest_due_first_then_by_name()
    {
        var alpha = ScriptedJob.Completing("AlphaJob");
        var bravo = ScriptedJob.Completing("BravoJob");
        var charlie = ScriptedJob.Completing("CharlieJob");
        var delta = ScriptedJob.Completing("DeltaJob");
        await using var harness = new JobRunnerHarness([delta, charlie, bravo, alpha]);
        var now = harness.NowUtc;
        harness.Store.Seed(JobStateRecord.CreateNew("AlphaJob", now.AddDays(-1)) with { LastCompletedRunStartedAtUtc = now.AddSeconds(-100) });
        harness.Store.Seed(JobStateRecord.CreateNew("BravoJob", now.AddDays(-1)) with
        {
            HasPendingWork = true,
            SavedState = "page=3",
            LastCompletedRunStartedAtUtc = now.AddSeconds(-10),
            LastStepFinishedAtUtc = now.AddSeconds(-300),
        });
        harness.Store.Seed(JobStateRecord.CreateNew("CharlieJob", now.AddDays(-1)) with { LastCompletedRunStartedAtUtc = now.AddSeconds(-10) });
        harness.Store.Seed(JobStateRecord.CreateNew("DeltaJob", now.AddDays(-1)) with { LastCompletedRunStartedAtUtc = now.AddSeconds(-100) });

        var report = await harness.Runner.RunCallAsync(null, CancellationToken.None);

        Assert.Equal(["BravoJob", "AlphaJob", "DeltaJob"], report.Steps.Select(step => step.JobName));
        Assert.Equal("page=3", Assert.Single(bravo.Contexts).SavedState);
        Assert.Empty(charlie.Contexts);
    }

    [Fact]
    public async Task The_job_parameter_runs_a_job_that_is_not_due()
    {
        var job = ScriptedJob.Completing("AlphaJob");
        var other = ScriptedJob.Completing("BravoJob");
        await using var harness = new JobRunnerHarness([job, other]);
        harness.Store.Seed(JobStateRecord.CreateNew("AlphaJob", harness.NowUtc.AddDays(-1)) with { LastCompletedRunStartedAtUtc = harness.NowUtc.AddSeconds(-5) });

        var report = await harness.Runner.RunCallAsync("AlphaJob", CancellationToken.None);

        Assert.Equal("AlphaJob", Assert.Single(report.Steps).JobName);
        Assert.Single(job.Contexts);
        Assert.Empty(other.Contexts);
    }

    [Fact]
    public async Task An_unknown_job_parameter_runs_nothing()
    {
        await using var harness = new JobRunnerHarness([ScriptedJob.Completing("AlphaJob")]);

        var report = await harness.Runner.RunCallAsync("NoSuchJob", CancellationToken.None);

        Assert.Equal(JobRunCallOutcome.UnknownJob, report.Outcome);
        Assert.Equal(0, harness.Lock.AcquiredCount);
    }

    [Fact]
    public async Task Handlers_are_called_after_a_success_after_a_failure_and_once_at_the_end()
    {
        var handler = new RecordingStepHandler();
        await using var harness = new JobRunnerHarness(
            [ScriptedJob.Completing("AlphaJob"), ScriptedJob.Failing("BravoJob")],
            handlers: [handler]);

        await harness.Runner.RunCallAsync(null, CancellationToken.None);

        Assert.Equal(
            [("AlphaJob", JobRunStatusNames.Succeeded), ("BravoJob", JobRunStatusNames.Failed), (null, null)],
            handler.Completions.Select(completion => (completion.JobName, completion.Status)));
    }

    [Fact]
    public async Task Handlers_are_called_once_at_the_end_of_a_call_with_no_step()
    {
        var handler = new RecordingStepHandler();
        await using var harness = new JobRunnerHarness([], handlers: [handler]);

        var report = await harness.Runner.RunCallAsync(null, CancellationToken.None);

        Assert.Empty(report.Steps);
        var completion = Assert.Single(handler.Completions);
        Assert.Null(completion.JobName);
        Assert.Null(completion.Status);
        Assert.Equal(harness.NowUtc, completion.CompletedAtUtc);
    }

    [Fact]
    public async Task A_throwing_handler_is_logged_as_a_warning_and_changes_nothing()
    {
        var handler = new RecordingStepHandler();
        var job = ScriptedJob.Completing("AlphaJob");
        await using var harness = new JobRunnerHarness([job], handlers: [new ThrowingStepHandler(), handler]);

        var report = await harness.Runner.RunCallAsync(null, CancellationToken.None);

        Assert.Equal(JobRunCallOutcome.Completed, report.Outcome);
        Assert.Equal(JobRunStatusNames.Succeeded, Assert.Single(report.Steps).Status);
        Assert.Equal(2, handler.Completions.Count);
        Assert.Equal(2, harness.RunnerLogs.Count(entry => entry.Level == LogLevel.Warning));
        Assert.DoesNotContain(harness.RunnerLogs, entry => entry.Level >= LogLevel.Error);
    }

    [Fact]
    public async Task A_held_lock_runs_nothing_and_answers_another_call_is_running()
    {
        var handler = new RecordingStepHandler();
        var job = ScriptedJob.Completing("AlphaJob");
        await using var harness = new JobRunnerHarness([job], handlers: [handler]);
        harness.Lock.IsHeldElsewhere = true;

        var report = await harness.Runner.RunCallAsync(null, CancellationToken.None);

        Assert.Equal(JobRunCallOutcome.LockHeld, report.Outcome);
        Assert.Equal("another call is running\n", report.ToText());
        Assert.Empty(job.Contexts);
        Assert.Empty(harness.Recorder.Rows);
        Assert.Empty(handler.Completions);
    }

    [Fact]
    public async Task An_abandoned_step_is_marked_failed_and_its_step_is_repeated_with_the_old_saved_state()
    {
        var job = ScriptedJob.Completing("BackfillJob");
        await using var harness = new JobRunnerHarness([job]);
        var now = harness.NowUtc;
        harness.Store.Seed(JobStateRecord.CreateNew("BackfillJob", now.AddDays(-1)) with
        {
            HasPendingWork = true,
            SavedState = "page=7",
            CurrentRunStartedAtUtc = now.AddMinutes(-30),
            LastStepFinishedAtUtc = now.AddMinutes(-20),
        });
        var abandonedIdentifier = harness.Recorder.Seed("BackfillJob", now.AddSeconds(-166), JobRunStatusNames.Running);
        var recentIdentifier = harness.Recorder.Seed("OtherJob", now.AddSeconds(-164), JobRunStatusNames.Running);

        await harness.Runner.RunCallAsync(null, CancellationToken.None);

        var abandoned = harness.Recorder.Rows.Single(row => row.Identifier == abandonedIdentifier);
        Assert.Equal(JobRunStatusNames.Failed, abandoned.Status);
        Assert.Equal(MySqlJobRunRecorder.AbandonedErrorText, abandoned.ErrorText);
        Assert.Equal(JobRunStatusNames.Running, harness.Recorder.Rows.Single(row => row.Identifier == recentIdentifier).Status);
        var context = Assert.Single(job.Contexts);
        Assert.Equal("page=7", context.SavedState);
        Assert.Equal(now.AddMinutes(-30), context.RunStartedAtUtc);
        Assert.Contains(harness.RunnerLogs, entry => entry.Level == LogLevel.Error && entry.Message.Contains("abandoned", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_missing_table_ends_the_call_with_an_error_that_names_it()
    {
        await using var harness = new JobRunnerHarness([ScriptedJob.Completing("AlphaJob")]);
        harness.Store.IsTableMissing = true;

        var report = await harness.Runner.RunCallAsync(null, CancellationToken.None);

        Assert.Equal(JobRunCallOutcome.TableMissing, report.Outcome);
        Assert.Contains("error: The table job_state does not exist.", report.ToText(), StringComparison.Ordinal);
        var logged = Assert.Single(harness.RunnerLogs, entry => entry.Level >= LogLevel.Error);
        Assert.Contains("job_state", logged.Message, StringComparison.Ordinal);
        Assert.False(harness.Lock.IsHeld);
    }

    [Fact]
    public async Task RunSingleJob_ignores_the_schedule_and_runs_until_the_run_completes()
    {
        var job = new ScriptedJob("BackfillJob", (context, _) => Task.FromResult(context.SavedState switch
        {
            null => JobStepResult.Continue("1", 1, 0, 2, "one"),
            "1" => JobStepResult.Continue("2", 1, 0, 1, "two"),
            _ => JobStepResult.Completed(1, 0, "three"),
        }));
        await using var harness = new JobRunnerHarness(
            [job],
            new Dictionary<string, string?> { ["Jobs:BackfillJob:Enabled"] = "false", ["Jobs:Enabled"] = "false" });

        var report = await harness.Runner.RunSingleJobAsync("BackfillJob", CancellationToken.None);

        Assert.Equal(JobRunCallOutcome.Completed, report.Outcome);
        Assert.Equal(3, report.Steps.Count);
        Assert.True(report.Steps[^1].IsComplete);
    }

    [Fact]
    public async Task RunSingleJob_records_a_skipped_row_when_the_lock_is_held()
    {
        await using var harness = new JobRunnerHarness([ScriptedJob.Completing("AlphaJob")]);
        harness.Lock.IsHeldElsewhere = true;

        var report = await harness.Runner.RunSingleJobAsync("AlphaJob", CancellationToken.None);

        Assert.Equal(JobRunCallOutcome.LockHeld, report.Outcome);
        Assert.Equal(JobRunStatusNames.Skipped, Assert.Single(harness.Recorder.Rows).Status);
    }
}
