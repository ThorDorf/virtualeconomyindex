using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition.Hosting;
using VirtualEconomyIndex.Data.Composition.Jobs;
using VirtualEconomyIndex.Worker.Scheduling.Hosting;

namespace VirtualEconomyIndex.Worker.Scheduling.Running;

/// <summary>
/// Runs due jobs step by step inside one <c>/jobs/run</c> call until the budget is used (architecture section 4.1
/// steps 3 to 7), or the steps of one job for <c>--run-job</c>. There is no timer: nothing runs unless a call asks.
/// </summary>
public sealed partial class JobRunner(
    IServiceScopeFactory scopeFactory,
    JobRegistry registry,
    JobScheduler scheduler,
    IJobRunLock runLock,
    IJobRunRecorder recorder,
    IJobStateStore stateStore,
    IOptionsMonitor<JobRunnerOptions> options,
    TimeProvider timeProvider,
    IHostApplicationLifetime applicationLifetime,
    JobCallActivity activity,
    ILogger<JobRunner> logger)
{
    /// <summary>From this many failures in a row a failed step is logged at <c>Critical</c> (architecture section 4.1 step 6).</summary>
    public const int CriticalConsecutiveFailureCount = 3;

    /// <summary>A step's token is cancelled this long after its timeout or the end of the call (architecture section 4.1 step 6).</summary>
    public static readonly TimeSpan CancellationGrace = TimeSpan.FromSeconds(5);

    /// <summary>A step that has not ended this long after its token was cancelled is left behind, so that the call ends and frees its lock.</summary>
    public static readonly TimeSpan AbandonGrace = TimeSpan.FromSeconds(10);

    /// <summary>The steps left behind that still run in this process; their jobs start no new step until they end.</summary>
    private readonly ConcurrentDictionary<string, Task> stuckSteps = new(StringComparer.Ordinal);

    /// <summary>
    /// One <c>/jobs/run</c> call: takes the lock, marks abandoned steps, runs the due jobs (or only
    /// <paramref name="onlyJobName"/>, due or not) one step at a time while at least <c>Jobs:MinimumStepSeconds</c> of the
    /// budget is left, calls every <see cref="IJobStepCompletedHandler"/> after each step and once at the end, and saves
    /// the <see cref="JobStateRecord.JobRunEndpointName"/> row. <paramref name="cancellationToken"/> should not be the
    /// request's token: when the URL cron stops waiting, the call still finishes its steps.
    /// </summary>
    public async Task<JobRunCallReport> RunCallAsync(string? onlyJobName, CancellationToken cancellationToken)
    {
        if (onlyJobName is not null && !registry.Contains(onlyJobName))
        {
            return JobRunCallReport.ForUnknownJob(onlyJobName);
        }

        activity.CallArrived();
        var settings = options.CurrentValue;
        var callStartedAtUtc = UtcNow();
        var budgetEndUtc = callStartedAtUtc + settings.StepBudget;

        using var callSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, applicationLifetime.ApplicationStopping);
        var callToken = callSource.Token;

        await using var lease = await runLock.TryAcquireAsync(callToken).ConfigureAwait(false);
        if (lease is null)
        {
            activity.LockWasHeld();
            LogLockHeld(logger);
            return JobRunCallReport.ForLockHeld();
        }

        var steps = new List<JobStepReport>();
        var stillDueCount = 0;
        JobRunCallOutcome outcome;
        string? message = null;
        try
        {
            var states = await PrepareAsync(settings, callStartedAtUtc, callToken).ConfigureAwait(false);
            IReadOnlyList<DueJob> dueJobs = onlyJobName is not null
                ? [new DueJob(onlyJobName, callStartedAtUtc, 0, IsOverdue: false)]
                : scheduler.GetDueJobs(states.ToDictionary(pair => pair.Key, pair => pair.Value.ToSnapshot(), StringComparer.Ordinal), UtcNow());

            // Jobs with the same place take turns. A first job that has more to do takes turns with the jobs that are neither
            // first nor last, so that a long download keeps neither the other prices nor those jobs waiting.
            var otherPosition = settings.FirstJobs.Count;
            var turn = 0;
            var waitingCount = 0;
            var queue = new PriorityQueue<DueJob, (int Position, int Turn)>(dueJobs.Where(job => !IsStuck(job)).Select(job => (job, (job.IsOverdue ? -1 : job.Position, turn++))));

            while (queue.Count > 0 && !callToken.IsCancellationRequested && budgetEndUtc - UtcNow() >= settings.MinimumStep)
            {
                var job = queue.Dequeue();
                if (onlyJobName is null && budgetEndUtc - UtcNow() < job.NeededTime)
                {
                    waitingCount++;
                    continue;
                }

                var jobName = job.JobName;
                var (step, state) = await RunStepAsync(jobName, states[jobName], budgetEndUtc, callToken).ConfigureAwait(false);
                states[jobName] = state;
                steps.Add(step);
                await NotifyHandlersAsync(new JobStepCompletion(jobName, step.Status, UtcNow()), callToken).ConfigureAwait(false);
                if (step.Status == JobRunStatusNames.Succeeded && !step.IsComplete)
                {
                    queue.Enqueue(job, (Math.Max(job.Position, otherPosition), turn++));
                }
            }

            stillDueCount = queue.Count + waitingCount;
            outcome = JobRunCallOutcome.Completed;
        }
        catch (JobTableMissingException exception)
        {
            LogTableMissing(logger, exception.TableName, exception);
            outcome = JobRunCallOutcome.TableMissing;
            message = exception.Message;
        }

        await NotifyHandlersAsync(new JobStepCompletion(null, null, UtcNow()), callToken).ConfigureAwait(false);

        var callFinishedAtUtc = UtcNow();
        var report = new JobRunCallReport(
            outcome,
            steps,
            Milliseconds(callFinishedAtUtc - callStartedAtUtc),
            Milliseconds(settings.StepBudget),
            stillDueCount,
            message);
        await SaveEndpointCallAsync(callStartedAtUtc, callFinishedAtUtc, report).ConfigureAwait(false);
        return report;
    }

    /// <summary>
    /// <c>--run-job &lt;Name&gt;</c>: under the same lock, ignoring the schedule and <c>Jobs:Enabled</c>, runs steps of
    /// <paramref name="jobName"/> until its run completes or a step fails. Each step gets its own budget of
    /// <c>Jobs:StepBudgetSeconds</c>. When another call holds the lock a <c>Skipped</c> row is recorded.
    /// </summary>
    public async Task<JobRunCallReport> RunSingleJobAsync(string jobName, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobName);

        if (!registry.Contains(jobName))
        {
            return JobRunCallReport.ForUnknownJob(jobName);
        }

        var settings = options.CurrentValue;
        var callStartedAtUtc = UtcNow();

        using var callSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, applicationLifetime.ApplicationStopping);
        var callToken = callSource.Token;

        await using var lease = await runLock.TryAcquireAsync(callToken).ConfigureAwait(false);
        if (lease is null)
        {
            activity.LockWasHeld();
            LogLockHeld(logger);
            await RecordSkippedAsync(jobName, callStartedAtUtc).ConfigureAwait(false);
            return JobRunCallReport.ForLockHeld();
        }

        var steps = new List<JobStepReport>();
        JobRunCallOutcome outcome;
        string? message = null;
        try
        {
            var states = await PrepareAsync(settings, callStartedAtUtc, callToken).ConfigureAwait(false);
            var state = states[jobName];
            while (!callToken.IsCancellationRequested)
            {
                var (step, newState) = await RunStepAsync(jobName, state, UtcNow() + settings.StepBudget, callToken).ConfigureAwait(false);
                state = newState;
                steps.Add(step);
                await NotifyHandlersAsync(new JobStepCompletion(jobName, step.Status, UtcNow()), callToken).ConfigureAwait(false);
                if (step.Status != JobRunStatusNames.Succeeded || step.IsComplete)
                {
                    break;
                }
            }

            outcome = JobRunCallOutcome.Completed;
        }
        catch (JobTableMissingException exception)
        {
            LogTableMissing(logger, exception.TableName, exception);
            outcome = JobRunCallOutcome.TableMissing;
            message = exception.Message;
        }

        await NotifyHandlersAsync(new JobStepCompletion(null, null, UtcNow()), callToken).ConfigureAwait(false);

        return new JobRunCallReport(outcome, steps, Milliseconds(UtcNow() - callStartedAtUtc), Milliseconds(settings.StepBudget), 0, message);
    }

    private async Task<Dictionary<string, JobStateRecord>> PrepareAsync(JobRunnerOptions settings, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var abandonedBeforeUtc = nowUtc - settings.StepBudget - settings.AbandonedStepGrace;
        var abandonedRuns = await recorder.MarkAbandonedAsync(abandonedBeforeUtc, cancellationToken).ConfigureAwait(false);
        foreach (var run in abandonedRuns)
        {
            await stateStore.EnsureAsync(run.JobName, nowUtc, cancellationToken).ConfigureAwait(false);
            var state = await stateStore
                .SaveFailedStepAsync(run.JobName, run.StartedAtUtc, nowUtc, MySqlJobRunRecorder.AbandonedErrorText, cancellationToken)
                .ConfigureAwait(false);
            LogStepAbandoned(logger, run.JobName, run.Identifier, state.ConsecutiveFailureCount);
        }

        var states = (await stateStore.GetAllAsync(cancellationToken).ConfigureAwait(false))
            .ToDictionary(state => state.JobName, StringComparer.Ordinal);
        foreach (var jobName in registry.JobNames)
        {
            if (!states.ContainsKey(jobName))
            {
                states[jobName] = await stateStore.EnsureAsync(jobName, nowUtc, cancellationToken).ConfigureAwait(false);
            }
        }

        return states;
    }

    private async Task<(JobStepReport Step, JobStateRecord State)> RunStepAsync(
        string jobName,
        JobStateRecord state,
        DateTime budgetEndUtc,
        CancellationToken callToken)
    {
        var schedule = scheduler.ReadSchedule(jobName);
        var stepStartedAtUtc = UtcNow();
        var isContinuing = state.HasPendingWork;
        var runStartedAtUtc = isContinuing ? state.CurrentRunStartedAtUtc ?? stepStartedAtUtc : stepStartedAtUtc;
        var timeoutEndUtc = stepStartedAtUtc.AddSeconds(schedule.TimeoutSeconds);
        var latestEndUtc = timeoutEndUtc < budgetEndUtc ? timeoutEndUtc : budgetEndUtc;
        var stepEndUtc = stepStartedAtUtc.AddSeconds(options.CurrentValue.StepSeconds);
        var deadlineUtc = stepEndUtc < latestEndUtc ? stepEndUtc : latestEndUtc;

        // The step's writes after it ends use no token: a step that was cancelled is still recorded.
        var runIdentifier = await recorder.StartAsync(jobName, stepStartedAtUtc, CancellationToken.None).ConfigureAwait(false);

        using var logScope = logger.BeginScope(new Dictionary<string, object?>
        {
            [ApplicationLogScopeNames.JobName] = jobName,
            [ApplicationLogScopeNames.JobRunIdentifier] = runIdentifier,
        });
        activity.StepStarted(jobName);
        LogStepStarted(logger, jobName, runIdentifier);

        var context = new JobStepContext(
            runIdentifier,
            stepStartedAtUtc,
            deadlineUtc,
            runStartedAtUtc,
            state.LastCompletedRunStartedAtUtc,
            isContinuing ? state.SavedState : null);

        JobStepResult? result = null;
        Exception? failure = null;
        var cancelAfter = latestEndUtc + CancellationGrace - stepStartedAtUtc;
        using var deadlineSource = new CancellationTokenSource(cancelAfter > TimeSpan.Zero ? cancelAfter : TimeSpan.FromMilliseconds(1), timeProvider);
        using var stepSource = CancellationTokenSource.CreateLinkedTokenSource(deadlineSource.Token, callToken);
        try
        {
            // On its own task, so that a step that never gives its thread back cannot hold the call either.
            var stepToken = stepSource.Token;
            var work = Task.Run(() => RunJobAsync(jobName, context, stepToken), CancellationToken.None);
            try
            {
                result = await work.WaitAsync(cancelAfter + AbandonGrace, timeProvider, CancellationToken.None).ConfigureAwait(false);
            }
            catch (TimeoutException) when (!work.IsCompleted)
            {
                stuckSteps[jobName] = work;
                throw new TimeoutException($"The step did not end after it was cancelled at {latestEndUtc:O}; the call went on without it.");
            }
        }
#pragma warning disable CA1031 // A failing job never stops the call or the process (architecture section 4.1 step 6).
        catch (Exception exception)
#pragma warning restore CA1031
        {
            failure = deadlineSource.IsCancellationRequested && exception is OperationCanceledException
                ? new TimeoutException($"The step was cancelled {CancellationGrace.TotalSeconds:0} seconds after its latest end {latestEndUtc:O}.", exception)
                : exception;
        }

        activity.StepFinished(jobName, hasFailed: result is null);
        var stepFinishedAtUtc = UtcNow();
        var duration = stepFinishedAtUtc - stepStartedAtUtc;
        if (result is not null)
        {
            await recorder.CompleteAsync(
                new JobRunCompletion(runIdentifier, JobRunStatusNames.Succeeded, stepFinishedAtUtc, result.ProcessedCount, result.FailedCount, result.Summary, null),
                CancellationToken.None).ConfigureAwait(false);
            var savedState = await stateStore.SaveSuccessfulStepAsync(
                new JobSuccessfulStep(jobName, runStartedAtUtc, stepStartedAtUtc, stepFinishedAtUtc, result),
                CancellationToken.None).ConfigureAwait(false);
            JobRunnerMetrics.RecordStep(jobName, JobRunStatusNames.Succeeded, duration);
            var milliseconds = Milliseconds(duration);
            LogStepSucceeded(logger, jobName, runIdentifier, milliseconds, result.ProcessedCount, result.FailedCount, result.RemainingCount, result.IsComplete);
            return (new JobStepReport(jobName, JobRunStatusNames.Succeeded, result.ProcessedCount, result.FailedCount, result.RemainingCount, milliseconds, result.IsComplete), savedState);
        }

        var error = failure!;
        await recorder.CompleteAsync(
            new JobRunCompletion(runIdentifier, JobRunStatusNames.Failed, stepFinishedAtUtc, 0, 0, error.Message, error.ToString()),
            CancellationToken.None).ConfigureAwait(false);
        var failedState = await stateStore
            .SaveFailedStepAsync(jobName, stepStartedAtUtc, stepFinishedAtUtc, error.Message, CancellationToken.None)
            .ConfigureAwait(false);
        JobRunnerMetrics.RecordStep(jobName, JobRunStatusNames.Failed, duration);
        if (failedState.ConsecutiveFailureCount >= CriticalConsecutiveFailureCount)
        {
            LogStepFailedCritical(logger, jobName, runIdentifier, failedState.ConsecutiveFailureCount, error);
        }
        else
        {
            LogStepFailed(logger, jobName, runIdentifier, failedState.ConsecutiveFailureCount, error);
        }

        return (new JobStepReport(jobName, JobRunStatusNames.Failed, 0, 0, state.RemainingCount, Milliseconds(duration), false), failedState);
    }

    private async Task<JobStepResult> RunJobAsync(string jobName, JobStepContext context, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var job = JobRegistry.Resolve(scope.ServiceProvider, jobName);
        return await job.RunStepAsync(context, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"The job '{jobName}' returned no step result.");
    }

    private bool IsStuck(DueJob job) => stuckSteps.TryGetValue(job.JobName, out var work) && !work.IsCompleted;

    private async Task NotifyHandlersAsync(JobStepCompletion completion, CancellationToken cancellationToken)
    {
        var limit = TimeSpan.FromSeconds(options.CurrentValue.HandlerSeconds);
        await using var scope = scopeFactory.CreateAsyncScope();
        foreach (var handler in scope.ServiceProvider.GetServices<IJobStepCompletedHandler>())
        {
            try
            {
                await Task.Run(() => handler.OnStepCompletedAsync(completion, cancellationToken), CancellationToken.None)
                    .WaitAsync(limit, timeProvider, CancellationToken.None)
                    .ConfigureAwait(false);
            }
#pragma warning disable CA1031 // A handler failure is logged at Warning and ignored (architecture section 4.1 step 6).
            catch (Exception exception)
#pragma warning restore CA1031
            {
                if (logger.IsEnabled(LogLevel.Warning))
                {
                    LogHandlerFailed(logger, handler.GetType(), exception);
                }
            }
        }
    }

    private async Task SaveEndpointCallAsync(DateTime callStartedAtUtc, DateTime callFinishedAtUtc, JobRunCallReport report)
    {
        try
        {
            await stateStore.SaveEndpointCallAsync(callStartedAtUtc, callFinishedAtUtc, report.ToSummaryLine(), CancellationToken.None).ConfigureAwait(false);
        }
        catch (JobTableMissingException exception) when (report.Outcome != JobRunCallOutcome.TableMissing)
        {
            LogTableMissing(logger, exception.TableName, exception);
        }
        catch (JobTableMissingException)
        {
            // Already logged when the call ended.
        }
    }

    private async Task RecordSkippedAsync(string jobName, DateTime skippedAtUtc)
    {
        try
        {
            await recorder.RecordSkippedAsync(jobName, skippedAtUtc, JobRunCallReport.LockHeldText, CancellationToken.None).ConfigureAwait(false);
        }
        catch (JobTableMissingException exception)
        {
            LogTableMissing(logger, exception.TableName, exception);
        }
    }

    private DateTime UtcNow()
    {
        return timeProvider.GetUtcNow().UtcDateTime;
    }

    private static long Milliseconds(TimeSpan duration)
    {
        return (long)duration.TotalMilliseconds;
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Job {JobName} step {JobRunIdentifier} started.")]
    private static partial void LogStepStarted(ILogger logger, string jobName, long jobRunIdentifier);

    [LoggerMessage(EventId = 2, Level = LogLevel.Information, Message = "Job {JobName} step {JobRunIdentifier} succeeded in {Milliseconds} milliseconds: processed {ProcessedCount}, failed {FailedCount}, remaining {RemainingCount}, run complete {IsComplete}.")]
    private static partial void LogStepSucceeded(ILogger logger, string jobName, long jobRunIdentifier, long milliseconds, int processedCount, int failedCount, int? remainingCount, bool isComplete);

    [LoggerMessage(EventId = 3, Level = LogLevel.Error, Message = "Job {JobName} step {JobRunIdentifier} failed ({ConsecutiveFailureCount} in a row).")]
    private static partial void LogStepFailed(ILogger logger, string jobName, long jobRunIdentifier, int consecutiveFailureCount, Exception exception);

    [LoggerMessage(EventId = 4, Level = LogLevel.Critical, Message = "Job {JobName} step {JobRunIdentifier} failed ({ConsecutiveFailureCount} in a row).")]
    private static partial void LogStepFailedCritical(ILogger logger, string jobName, long jobRunIdentifier, int consecutiveFailureCount, Exception exception);

    [LoggerMessage(EventId = 5, Level = LogLevel.Error, Message = "Job {JobName} step {JobRunIdentifier} was abandoned when the process stopped ({ConsecutiveFailureCount} failures in a row).")]
    private static partial void LogStepAbandoned(ILogger logger, string jobName, long jobRunIdentifier, int consecutiveFailureCount);

    [LoggerMessage(EventId = 6, Level = LogLevel.Error, Message = "The job runner cannot run: the table {TableName} does not exist.")]
    private static partial void LogTableMissing(ILogger logger, string tableName, Exception exception);

    [LoggerMessage(EventId = 7, Level = LogLevel.Warning, Message = "The job step handler {HandlerType} failed.")]
    private static partial void LogHandlerFailed(ILogger logger, Type handlerType, Exception exception);

    [LoggerMessage(EventId = 8, Level = LogLevel.Information, Message = "Another call holds the jobs:run lock; nothing runs.")]
    private static partial void LogLockHeld(ILogger logger);
}
