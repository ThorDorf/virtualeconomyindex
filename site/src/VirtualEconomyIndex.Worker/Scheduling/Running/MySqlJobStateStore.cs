using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Scheduling.Running;

/// <summary>
/// <see cref="IJobStateStore"/> on the <c>job_state</c> columns of architecture section 4.1, with parameterised SQL
/// through the singleton <see cref="MySqlDataSource"/> and no entity class.
/// </summary>
public sealed class MySqlJobStateStore(MySqlDataSource dataSource) : IJobStateStore
{
    public const string TableName = "job_state";

    private const string SelectColumns =
        "SELECT job_name, saved_state, has_pending_work, current_run_started_at_utc, last_completed_run_started_at_utc, "
        + "last_completed_at_utc, last_step_started_at_utc, last_step_finished_at_utc, remaining_count, "
        + "consecutive_failure_count, last_summary, created_at_utc, updated_at_utc FROM job_state";

    private const string SelectAllStatement = SelectColumns + " ORDER BY job_name";

    private const string SelectOneStatement = SelectColumns + " WHERE job_name = @jobName";

    private const string EnsureStatement =
        "INSERT INTO job_state (job_name, has_pending_work, consecutive_failure_count, created_at_utc, updated_at_utc) "
        + "VALUES (@jobName, 0, 0, @nowUtc, @nowUtc) ON DUPLICATE KEY UPDATE job_name = job_name";

    private const string SuccessfulStepStatement =
        "UPDATE job_state SET saved_state = @savedState, has_pending_work = @hasPendingWork, "
        + "current_run_started_at_utc = @currentRunStartedAtUtc, "
        + "last_completed_run_started_at_utc = CASE WHEN @isComplete THEN @runStartedAtUtc ELSE last_completed_run_started_at_utc END, "
        + "last_completed_at_utc = CASE WHEN @isComplete THEN @stepFinishedAtUtc ELSE last_completed_at_utc END, "
        + "last_step_started_at_utc = @stepStartedAtUtc, last_step_finished_at_utc = @stepFinishedAtUtc, "
        + "remaining_count = @remainingCount, consecutive_failure_count = 0, last_summary = @summary, updated_at_utc = @stepFinishedAtUtc "
        + "WHERE job_name = @jobName";

    private const string FailedStepStatement =
        "UPDATE job_state SET consecutive_failure_count = consecutive_failure_count + 1, "
        + "last_step_started_at_utc = @stepStartedAtUtc, last_step_finished_at_utc = @stepFinishedAtUtc, "
        + "last_summary = @summary, updated_at_utc = @stepFinishedAtUtc WHERE job_name = @jobName";

    private const string EndpointCallStatement =
        "INSERT INTO job_state (job_name, has_pending_work, last_step_started_at_utc, last_step_finished_at_utc, "
        + "consecutive_failure_count, last_summary, created_at_utc, updated_at_utc) "
        + "VALUES (@jobName, 0, @callStartedAtUtc, @callFinishedAtUtc, 0, @summary, @callFinishedAtUtc, @callFinishedAtUtc) "
        + "ON DUPLICATE KEY UPDATE last_step_started_at_utc = @callStartedAtUtc, last_step_finished_at_utc = @callFinishedAtUtc, "
        + "last_summary = @summary, updated_at_utc = @callFinishedAtUtc";

    public async Task<IReadOnlyList<JobStateRecord>> GetAllAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = SelectAllStatement;
            return await ReadRecordsAsync(command, cancellationToken).ConfigureAwait(false);
        }
        catch (MySqlException exception) when (JobDatabaseText.IsMissingTable(exception))
        {
            throw JobTableMissingException.ForTable(TableName, exception);
        }
    }

    public async Task<JobStateRecord> EnsureAsync(string jobName, DateTime nowUtc, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobName);

        try
        {
            await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = EnsureStatement;
                command.Parameters.AddWithValue("@jobName", jobName);
                command.Parameters.AddWithValue("@nowUtc", nowUtc);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            return await ReadOneAsync(connection, jobName, cancellationToken).ConfigureAwait(false);
        }
        catch (MySqlException exception) when (JobDatabaseText.IsMissingTable(exception))
        {
            throw JobTableMissingException.ForTable(TableName, exception);
        }
    }

    public async Task<JobStateRecord> SaveSuccessfulStepAsync(JobSuccessfulStep successfulStep, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(successfulStep);

        var result = successfulStep.Result;
        try
        {
            await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = SuccessfulStepStatement;
                command.Parameters.AddWithValue("@jobName", successfulStep.JobName);
                command.Parameters.AddWithValue("@savedState", JobDatabaseText.ValueOrNull(result.IsComplete ? null : result.SavedState));
                command.Parameters.AddWithValue("@hasPendingWork", !result.IsComplete);
                command.Parameters.AddWithValue("@currentRunStartedAtUtc", JobDatabaseText.ValueOrNull(result.IsComplete ? null : successfulStep.RunStartedAtUtc));
                command.Parameters.AddWithValue("@isComplete", result.IsComplete);
                command.Parameters.AddWithValue("@runStartedAtUtc", successfulStep.RunStartedAtUtc);
                command.Parameters.AddWithValue("@stepStartedAtUtc", successfulStep.StepStartedAtUtc);
                command.Parameters.AddWithValue("@stepFinishedAtUtc", successfulStep.StepFinishedAtUtc);
                command.Parameters.AddWithValue("@remainingCount", JobDatabaseText.ValueOrNull(result.RemainingCount));
                command.Parameters.AddWithValue("@summary", JobDatabaseText.ValueOrNull(JobDatabaseText.Truncate(result.Summary, JobDatabaseText.SummaryMaximumLength)));
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            return await ReadOneAsync(connection, successfulStep.JobName, cancellationToken).ConfigureAwait(false);
        }
        catch (MySqlException exception) when (JobDatabaseText.IsMissingTable(exception))
        {
            throw JobTableMissingException.ForTable(TableName, exception);
        }
    }

    public async Task<JobStateRecord> SaveFailedStepAsync(
        string jobName,
        DateTime stepStartedAtUtc,
        DateTime stepFinishedAtUtc,
        string summary,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobName);

        try
        {
            await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = FailedStepStatement;
                command.Parameters.AddWithValue("@jobName", jobName);
                command.Parameters.AddWithValue("@stepStartedAtUtc", stepStartedAtUtc);
                command.Parameters.AddWithValue("@stepFinishedAtUtc", stepFinishedAtUtc);
                command.Parameters.AddWithValue("@summary", JobDatabaseText.ValueOrNull(JobDatabaseText.Truncate(summary, JobDatabaseText.SummaryMaximumLength)));
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            return await ReadOneAsync(connection, jobName, cancellationToken).ConfigureAwait(false);
        }
        catch (MySqlException exception) when (JobDatabaseText.IsMissingTable(exception))
        {
            throw JobTableMissingException.ForTable(TableName, exception);
        }
    }

    public async Task SaveEndpointCallAsync(DateTime callStartedAtUtc, DateTime callFinishedAtUtc, string summary, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = EndpointCallStatement;
            command.Parameters.AddWithValue("@jobName", JobStateRecord.JobRunEndpointName);
            command.Parameters.AddWithValue("@callStartedAtUtc", callStartedAtUtc);
            command.Parameters.AddWithValue("@callFinishedAtUtc", callFinishedAtUtc);
            command.Parameters.AddWithValue("@summary", JobDatabaseText.ValueOrNull(JobDatabaseText.Truncate(summary, JobDatabaseText.SummaryMaximumLength)));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (MySqlException exception) when (JobDatabaseText.IsMissingTable(exception))
        {
            throw JobTableMissingException.ForTable(TableName, exception);
        }
    }

    private static async Task<JobStateRecord> ReadOneAsync(MySqlConnection connection, string jobName, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = SelectOneStatement;
        command.Parameters.AddWithValue("@jobName", jobName);
        var records = await ReadRecordsAsync(command, cancellationToken).ConfigureAwait(false);
        return records.Count == 1
            ? records[0]
            : throw new InvalidOperationException($"The job_state row of '{jobName}' does not exist.");
    }

    private static async Task<IReadOnlyList<JobStateRecord>> ReadRecordsAsync(MySqlCommand command, CancellationToken cancellationToken)
    {
        var records = new List<JobStateRecord>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            records.Add(new JobStateRecord(
                reader.GetString(0),
                reader.IsDBNull(1) ? null : reader.GetString(1),
                reader.GetBoolean(2),
                JobDatabaseText.ReadUtc(reader, 3),
                JobDatabaseText.ReadUtc(reader, 4),
                JobDatabaseText.ReadUtc(reader, 5),
                JobDatabaseText.ReadUtc(reader, 6),
                JobDatabaseText.ReadUtc(reader, 7),
                reader.IsDBNull(8) ? null : reader.GetInt32(8),
                reader.GetInt32(9),
                reader.IsDBNull(10) ? null : reader.GetString(10),
                JobDatabaseText.ReadUtc(reader, 11)!.Value,
                JobDatabaseText.ReadUtc(reader, 12)!.Value));
        }

        return records;
    }
}
