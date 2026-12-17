using VirtualEconomyIndex.Worker.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

/// <summary>An <see cref="IJobRunRecorder"/> in memory with the same rules as <see cref="MySqlJobRunRecorder"/>.</summary>
public sealed class InMemoryJobRunRecorder(TimeProvider timeProvider) : IJobRunRecorder
{
    private readonly List<RecordedJobRun> rows = [];
    private readonly Lock gate = new();

    public bool IsTableMissing { get; set; }

    public IReadOnlyList<RecordedJobRun> Rows
    {
        get
        {
            lock (gate)
            {
                return rows.ToList();
            }
        }
    }

    public Task<long> StartAsync(string jobName, DateTime startedAtUtc, CancellationToken cancellationToken)
    {
        return Task.FromResult(Insert(jobName, startedAtUtc, null, JobRunStatusNames.Running, null));
    }

    public Task<long> RecordSkippedAsync(string jobName, DateTime skippedAtUtc, string summary, CancellationToken cancellationToken)
    {
        return Task.FromResult(Insert(jobName, skippedAtUtc, skippedAtUtc, JobRunStatusNames.Skipped, summary));
    }

    public Task CompleteAsync(JobRunCompletion completion, CancellationToken cancellationToken)
    {
        ThrowWhenMissing();
        lock (gate)
        {
            var index = rows.FindIndex(row => row.Identifier == completion.Identifier);
            rows[index] = rows[index] with
            {
                FinishedAtUtc = completion.FinishedAtUtc,
                Status = completion.Status,
                ProcessedCount = completion.ProcessedCount,
                FailedCount = completion.FailedCount,
                Summary = completion.Summary,
                ErrorText = completion.ErrorText,
            };
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<AbandonedJobRun>> MarkAbandonedAsync(DateTime startedBeforeUtc, CancellationToken cancellationToken)
    {
        ThrowWhenMissing();
        var abandoned = new List<AbandonedJobRun>();
        lock (gate)
        {
            for (var index = 0; index < rows.Count; index++)
            {
                var row = rows[index];
                if (row.Status == JobRunStatusNames.Running && row.StartedAtUtc < startedBeforeUtc)
                {
                    rows[index] = row with
                    {
                        Status = JobRunStatusNames.Failed,
                        FinishedAtUtc = timeProvider.GetUtcNow().UtcDateTime,
                        ErrorText = MySqlJobRunRecorder.AbandonedErrorText,
                    };
                    abandoned.Add(new AbandonedJobRun(row.Identifier, row.JobName, row.StartedAtUtc));
                }
            }
        }

        return Task.FromResult<IReadOnlyList<AbandonedJobRun>>(abandoned);
    }

    /// <summary>Adds a row as a recycle would have left it.</summary>
    public long Seed(string jobName, DateTime startedAtUtc, string status)
    {
        return Insert(jobName, startedAtUtc, null, status, null);
    }

    private long Insert(string jobName, DateTime startedAtUtc, DateTime? finishedAtUtc, string status, string? summary)
    {
        ThrowWhenMissing();
        lock (gate)
        {
            var identifier = rows.Count + 1L;
            rows.Add(new RecordedJobRun(identifier, jobName, startedAtUtc, finishedAtUtc, status, 0, 0, summary, null));
            return identifier;
        }
    }

    private void ThrowWhenMissing()
    {
        if (IsTableMissing)
        {
            throw JobTableMissingException.ForTable(MySqlJobRunRecorder.TableName, null);
        }
    }
}
