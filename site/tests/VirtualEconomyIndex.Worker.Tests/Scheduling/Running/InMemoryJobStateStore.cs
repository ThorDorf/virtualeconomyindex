using VirtualEconomyIndex.Worker.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

/// <summary>An <see cref="IJobStateStore"/> in memory with the same rules as <see cref="MySqlJobStateStore"/>.</summary>
public sealed class InMemoryJobStateStore : IJobStateStore
{
    private readonly Dictionary<string, JobStateRecord> rows = new(StringComparer.Ordinal);
    private readonly Lock gate = new();

    public bool IsTableMissing { get; set; }

    public JobStateRecord? Find(string jobName)
    {
        lock (gate)
        {
            return rows.GetValueOrDefault(jobName);
        }
    }

    public void Seed(JobStateRecord record)
    {
        lock (gate)
        {
            rows[record.JobName] = record;
        }
    }

    public Task<IReadOnlyList<JobStateRecord>> GetAllAsync(CancellationToken cancellationToken)
    {
        ThrowWhenMissing();
        lock (gate)
        {
            return Task.FromResult<IReadOnlyList<JobStateRecord>>(rows.Values.OrderBy(row => row.JobName, StringComparer.Ordinal).ToList());
        }
    }

    public Task<JobStateRecord> EnsureAsync(string jobName, DateTime nowUtc, CancellationToken cancellationToken)
    {
        ThrowWhenMissing();
        lock (gate)
        {
            if (!rows.TryGetValue(jobName, out var row))
            {
                row = JobStateRecord.CreateNew(jobName, nowUtc);
                rows[jobName] = row;
            }

            return Task.FromResult(row);
        }
    }

    public Task<JobStateRecord> SaveSuccessfulStepAsync(JobSuccessfulStep successfulStep, CancellationToken cancellationToken)
    {
        ThrowWhenMissing();
        var result = successfulStep.Result;
        lock (gate)
        {
            var row = rows[successfulStep.JobName];
            row = row with
            {
                SavedState = result.IsComplete ? null : result.SavedState,
                HasPendingWork = !result.IsComplete,
                CurrentRunStartedAtUtc = result.IsComplete ? null : successfulStep.RunStartedAtUtc,
                LastCompletedRunStartedAtUtc = result.IsComplete ? successfulStep.RunStartedAtUtc : row.LastCompletedRunStartedAtUtc,
                LastCompletedAtUtc = result.IsComplete ? successfulStep.StepFinishedAtUtc : row.LastCompletedAtUtc,
                LastStepStartedAtUtc = successfulStep.StepStartedAtUtc,
                LastStepFinishedAtUtc = successfulStep.StepFinishedAtUtc,
                RemainingCount = result.RemainingCount,
                ConsecutiveFailureCount = 0,
                LastSummary = result.Summary,
                UpdatedAtUtc = successfulStep.StepFinishedAtUtc,
            };
            rows[successfulStep.JobName] = row;
            return Task.FromResult(row);
        }
    }

    public Task<JobStateRecord> SaveFailedStepAsync(string jobName, DateTime stepStartedAtUtc, DateTime stepFinishedAtUtc, string summary, CancellationToken cancellationToken)
    {
        ThrowWhenMissing();
        lock (gate)
        {
            var row = rows[jobName];
            row = row with
            {
                ConsecutiveFailureCount = row.ConsecutiveFailureCount + 1,
                LastStepStartedAtUtc = stepStartedAtUtc,
                LastStepFinishedAtUtc = stepFinishedAtUtc,
                LastSummary = summary,
                UpdatedAtUtc = stepFinishedAtUtc,
            };
            rows[jobName] = row;
            return Task.FromResult(row);
        }
    }

    public Task SaveEndpointCallAsync(DateTime callStartedAtUtc, DateTime callFinishedAtUtc, string summary, CancellationToken cancellationToken)
    {
        ThrowWhenMissing();
        lock (gate)
        {
            var row = rows.GetValueOrDefault(JobStateRecord.JobRunEndpointName)
                ?? JobStateRecord.CreateNew(JobStateRecord.JobRunEndpointName, callFinishedAtUtc);
            rows[JobStateRecord.JobRunEndpointName] = row with
            {
                LastStepStartedAtUtc = callStartedAtUtc,
                LastStepFinishedAtUtc = callFinishedAtUtc,
                LastSummary = summary,
                UpdatedAtUtc = callFinishedAtUtc,
            };
        }

        return Task.CompletedTask;
    }

    private void ThrowWhenMissing()
    {
        if (IsTableMissing)
        {
            throw JobTableMissingException.ForTable(MySqlJobStateStore.TableName, null);
        }
    }
}
