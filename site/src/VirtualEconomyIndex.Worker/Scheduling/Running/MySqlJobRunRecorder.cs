using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Scheduling.Running;

/// <summary>
/// <see cref="IJobRunRecorder"/> on the columns of <c>job_runs</c> (data model section 2.6), with parameterised SQL through
/// the singleton <see cref="MySqlDataSource"/> and no entity class (architecture section 4.1).
/// </summary>
public sealed class MySqlJobRunRecorder(MySqlDataSource dataSource, TimeProvider timeProvider) : IJobRunRecorder
{
    public const string TableName = "job_runs";

    /// <summary>The error text of a step that a recycle interrupted (architecture section 4.1 step 4).</summary>
    public const string AbandonedErrorText = "abandoned: the process stopped during the step";

    private const string InsertStatement =
        "INSERT INTO job_runs (job_name, started_at_utc, finished_at_utc, status, processed_count, failed_count, summary, host_name, created_at_utc) "
        + "VALUES (@jobName, @startedAtUtc, @finishedAtUtc, @status, 0, 0, @summary, @hostName, @startedAtUtc)";

    private const string CompleteStatement =
        "UPDATE job_runs SET finished_at_utc = @finishedAtUtc, status = @status, processed_count = @processedCount, "
        + "failed_count = @failedCount, summary = @summary, error_text = @errorText WHERE identifier = @identifier";

    private const string SelectAbandonedStatement =
        "SELECT identifier, job_name, started_at_utc FROM job_runs WHERE status = @running AND started_at_utc < @startedBeforeUtc "
        + "ORDER BY identifier";

    private const string MarkAbandonedStatement =
        "UPDATE job_runs SET status = @failed, finished_at_utc = @finishedAtUtc, error_text = @errorText "
        + "WHERE identifier = @identifier AND status = @running";

    private static readonly string HostName = JobDatabaseText.Truncate(Environment.MachineName, JobDatabaseText.NameMaximumLength) ?? string.Empty;

    public Task<long> StartAsync(string jobName, DateTime startedAtUtc, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobName);
        return InsertAsync(jobName, startedAtUtc, null, JobRunStatusNames.Running, null, cancellationToken);
    }

    public Task<long> RecordSkippedAsync(string jobName, DateTime skippedAtUtc, string summary, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobName);
        return InsertAsync(jobName, skippedAtUtc, skippedAtUtc, JobRunStatusNames.Skipped, summary, cancellationToken);
    }

    public async Task CompleteAsync(JobRunCompletion completion, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(completion);

        try
        {
            await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = CompleteStatement;
            command.Parameters.AddWithValue("@identifier", completion.Identifier);
            command.Parameters.AddWithValue("@finishedAtUtc", completion.FinishedAtUtc);
            command.Parameters.AddWithValue("@status", completion.Status);
            command.Parameters.AddWithValue("@processedCount", completion.ProcessedCount);
            command.Parameters.AddWithValue("@failedCount", completion.FailedCount);
            command.Parameters.AddWithValue("@summary", JobDatabaseText.ValueOrNull(JobDatabaseText.Truncate(completion.Summary, JobDatabaseText.SummaryMaximumLength)));
            command.Parameters.AddWithValue("@errorText", JobDatabaseText.ValueOrNull(JobDatabaseText.Truncate(completion.ErrorText, JobDatabaseText.LongTextMaximumLength)));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (MySqlException exception) when (JobDatabaseText.IsMissingTable(exception))
        {
            throw JobTableMissingException.ForTable(TableName, exception);
        }
    }

    public async Task<IReadOnlyList<AbandonedJobRun>> MarkAbandonedAsync(DateTime startedBeforeUtc, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            var abandoned = new List<AbandonedJobRun>();
            await using (var select = connection.CreateCommand())
            {
                select.CommandText = SelectAbandonedStatement;
                select.Parameters.AddWithValue("@running", JobRunStatusNames.Running);
                select.Parameters.AddWithValue("@startedBeforeUtc", startedBeforeUtc);
                await using var reader = await select.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    abandoned.Add(new AbandonedJobRun(reader.GetInt64(0), reader.GetString(1), JobDatabaseText.ReadUtc(reader, 2)!.Value));
                }
            }

            var finishedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
            var marked = new List<AbandonedJobRun>(abandoned.Count);
            foreach (var run in abandoned)
            {
                await using var update = connection.CreateCommand();
                update.CommandText = MarkAbandonedStatement;
                update.Parameters.AddWithValue("@failed", JobRunStatusNames.Failed);
                update.Parameters.AddWithValue("@running", JobRunStatusNames.Running);
                update.Parameters.AddWithValue("@finishedAtUtc", finishedAtUtc);
                update.Parameters.AddWithValue("@errorText", AbandonedErrorText);
                update.Parameters.AddWithValue("@identifier", run.Identifier);
                if (await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) > 0)
                {
                    marked.Add(run);
                }
            }

            return marked;
        }
        catch (MySqlException exception) when (JobDatabaseText.IsMissingTable(exception))
        {
            throw JobTableMissingException.ForTable(TableName, exception);
        }
    }

    private async Task<long> InsertAsync(
        string jobName,
        DateTime startedAtUtc,
        DateTime? finishedAtUtc,
        string status,
        string? summary,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = InsertStatement;
            command.Parameters.AddWithValue("@jobName", JobDatabaseText.Truncate(jobName, JobDatabaseText.NameMaximumLength));
            command.Parameters.AddWithValue("@startedAtUtc", startedAtUtc);
            command.Parameters.AddWithValue("@finishedAtUtc", JobDatabaseText.ValueOrNull(finishedAtUtc));
            command.Parameters.AddWithValue("@status", status);
            command.Parameters.AddWithValue("@summary", JobDatabaseText.ValueOrNull(JobDatabaseText.Truncate(summary, JobDatabaseText.SummaryMaximumLength)));
            command.Parameters.AddWithValue("@hostName", HostName);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            return command.LastInsertedId;
        }
        catch (MySqlException exception) when (JobDatabaseText.IsMissingTable(exception))
        {
            throw JobTableMissingException.ForTable(TableName, exception);
        }
    }
}
