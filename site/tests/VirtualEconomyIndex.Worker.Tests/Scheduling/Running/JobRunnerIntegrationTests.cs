using MySqlConnector;
using VirtualEconomyIndex.Worker.Scheduling;
using VirtualEconomyIndex.Worker.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

/// <summary>The job runner against MySQL 8.4 (architecture section 4.1).</summary>
[Trait("Category", "Integration")]
[Collection(JobDatabaseDefinition.Name)]
public sealed class JobRunnerIntegrationTests(JobDatabaseFixture database)
{
    [Fact]
    public async Task A_continued_and_a_completed_step_write_their_rows()
    {
        var connectionString = await database.CreateDatabaseAsync();
        var job = new ScriptedJob("BackfillJob", (context, _) => Task.FromResult(context.SavedState is null
            ? JobStepResult.Continue("{\"page\":2}", 10, 1, 5, "first page")
            : JobStepResult.Completed(5, 0, "last page")));
        await using var harness = new DatabaseJobRunnerHarness(connectionString, [job]);

        var report = await harness.Runner.RunCallAsync(null, CancellationToken.None);

        Assert.Equal(JobRunCallOutcome.Completed, report.Outcome);
        Assert.Equal(2, report.Steps.Count);
        Assert.Equal("{\"page\":2}", job.Contexts[1].SavedState);
        Assert.Equal(2L, await JobDatabaseFixture.ScalarAsync(connectionString, "SELECT COUNT(*) FROM job_runs WHERE job_name = 'BackfillJob' AND status = 'Succeeded' AND finished_at_utc IS NOT NULL"));
        Assert.Equal(2L, await JobDatabaseFixture.ScalarAsync(connectionString, "SELECT COUNT(*) FROM job_runs WHERE job_name = 'BackfillJob' AND created_at_utc = started_at_utc"));
        Assert.Equal(10, await JobDatabaseFixture.ScalarAsync(connectionString, "SELECT processed_count FROM job_runs WHERE summary = 'first page'"));
        Assert.Equal(job.Contexts[0].JobRunIdentifier, Convert.ToInt64(await JobDatabaseFixture.ScalarAsync(connectionString, "SELECT identifier FROM job_runs WHERE summary = 'first page'"), System.Globalization.CultureInfo.InvariantCulture));

        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT saved_state, has_pending_work, current_run_started_at_utc, last_completed_run_started_at_utc, last_completed_at_utc, consecutive_failure_count, last_summary FROM job_state WHERE job_name = 'BackfillJob'";
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.True(reader.IsDBNull(0));
        Assert.False(reader.GetBoolean(1));
        Assert.True(reader.IsDBNull(2));
        Assert.Equal(job.Contexts[0].StepStartedAtUtc, DateTime.SpecifyKind(reader.GetDateTime(3), DateTimeKind.Utc), TimeSpan.FromMilliseconds(1));
        Assert.False(reader.IsDBNull(4));
        Assert.Equal(0, reader.GetInt32(5));
        Assert.Equal("last page", reader.GetString(6));
        await reader.CloseAsync();

        Assert.StartsWith("budget milliseconds=", (string?)await JobDatabaseFixture.ScalarAsync(connectionString, "SELECT last_summary FROM job_state WHERE job_name = 'JobRunEndpoint'"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_continued_step_saves_pending_work_and_its_state()
    {
        var connectionString = await database.CreateDatabaseAsync();
        await using var dataSource = new MySqlDataSourceBuilder(connectionString).Build();
        var store = new MySqlJobStateStore(dataSource);
        var runStartedAtUtc = new DateTime(2026, 12, 17, 11, 0, 0, DateTimeKind.Utc);
        var stepStartedAtUtc = runStartedAtUtc.AddMinutes(5);
        await store.EnsureAsync("BackfillJob", runStartedAtUtc, CancellationToken.None);

        var saved = await store.SaveSuccessfulStepAsync(
            new JobSuccessfulStep("BackfillJob", runStartedAtUtc, stepStartedAtUtc, stepStartedAtUtc.AddSeconds(30), JobStepResult.Continue("page=2", 1, 0, 9, "page")),
            CancellationToken.None);

        Assert.True(saved.HasPendingWork);
        Assert.Equal("page=2", saved.SavedState);
        Assert.Equal(9, saved.RemainingCount);
        Assert.Equal(runStartedAtUtc, saved.CurrentRunStartedAtUtc);
        Assert.Equal(stepStartedAtUtc, saved.LastStepStartedAtUtc);
        Assert.Equal(stepStartedAtUtc.AddSeconds(30), saved.LastStepFinishedAtUtc);
        Assert.Null(saved.LastCompletedRunStartedAtUtc);
        Assert.Equal(runStartedAtUtc, saved.CreatedAtUtc);
        Assert.Equal(DateTimeKind.Utc, saved.CreatedAtUtc.Kind);
    }

    [Fact]
    public async Task A_second_concurrent_call_answers_another_call_is_running()
    {
        var connectionString = await database.CreateDatabaseAsync();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var job = new ScriptedJob("SlowJob", async (_, _) =>
        {
            started.SetResult();
            await release.Task;
            return JobStepResult.Completed(1, 0, "slow");
        });
        await using var harness = new DatabaseJobRunnerHarness(connectionString, [job]);

        var first = harness.Runner.RunCallAsync(null, CancellationToken.None);
        await started.Task;
        var second = await harness.Runner.RunCallAsync(null, CancellationToken.None);
        release.SetResult();
        var firstReport = await first;

        Assert.Equal(JobRunCallOutcome.LockHeld, second.Outcome);
        Assert.Equal("another call is running\n", second.ToText());
        Assert.Equal(JobRunCallOutcome.Completed, firstReport.Outcome);
        var third = await harness.Runner.RunCallAsync("SlowJob", CancellationToken.None);
        Assert.Equal(JobRunCallOutcome.Completed, third.Outcome);
    }

    [Fact]
    public async Task Closing_the_lock_connection_frees_the_lock()
    {
        var connectionString = await database.CreateDatabaseAsync();
        await using var harness = new DatabaseJobRunnerHarness(connectionString, []);
        var lease = await harness.Lock.TryAcquireAsync(CancellationToken.None);
        Assert.NotNull(lease);
        Assert.Null(await harness.Lock.TryAcquireAsync(CancellationToken.None));

        // A recycle closes the connection without RELEASE_LOCK; KILL does the same from the server side.
        var databaseName = new MySqlConnectionStringBuilder(connectionString).Database;
        var holder = await JobDatabaseFixture.ScalarAsync(connectionString, "SELECT IS_USED_LOCK(@lockName)", ("@lockName", MySqlJobRunLock.BuildLockName(databaseName)));
        Assert.NotNull(holder);
        await JobDatabaseFixture.ExecuteAsync(connectionString, "KILL " + Convert.ToInt64(holder, System.Globalization.CultureInfo.InvariantCulture).ToString(System.Globalization.CultureInfo.InvariantCulture));

        await using var next = await WaitForLockAsync(harness.Lock);
        Assert.NotNull(next);
        await lease.DisposeAsync();
    }

    [Fact]
    public async Task Disposing_the_lease_releases_the_lock()
    {
        var connectionString = await database.CreateDatabaseAsync();
        await using var harness = new DatabaseJobRunnerHarness(connectionString, []);

        var lease = await harness.Lock.TryAcquireAsync(CancellationToken.None);
        Assert.NotNull(lease);
        await lease.DisposeAsync();
        await using var again = await harness.Lock.TryAcquireAsync(CancellationToken.None);

        Assert.NotNull(again);
    }

    [Fact]
    public async Task A_second_database_on_the_same_server_is_not_blocked_by_the_lock()
    {
        var firstConnectionString = await database.CreateDatabaseAsync();
        var secondConnectionString = await database.CreateDatabaseAsync();
        await using var first = new DatabaseJobRunnerHarness(firstConnectionString, []);
        await using var second = new DatabaseJobRunnerHarness(secondConnectionString, []);

        await using var firstLease = await first.Lock.TryAcquireAsync(CancellationToken.None);
        await using var secondLease = await second.Lock.TryAcquireAsync(CancellationToken.None);

        Assert.NotNull(firstLease);
        Assert.NotNull(secondLease);
        Assert.Null(await first.Lock.TryAcquireAsync(CancellationToken.None));
    }

    [Fact]
    public async Task An_abandoned_step_is_marked_failed_and_repeated_with_the_old_saved_state()
    {
        var connectionString = await database.CreateDatabaseAsync();
        var startedAtUtc = DateTime.UtcNow.AddMinutes(-10);
        await JobDatabaseFixture.ExecuteAsync(
            connectionString,
            "INSERT INTO job_state (job_name, saved_state, has_pending_work, current_run_started_at_utc, last_step_started_at_utc, consecutive_failure_count, created_at_utc, updated_at_utc) "
            + "VALUES ('BackfillJob', 'page=5', 1, @runStartedAtUtc, @startedAtUtc, 0, @runStartedAtUtc, @startedAtUtc)",
            ("@runStartedAtUtc", startedAtUtc.AddMinutes(-30)),
            ("@startedAtUtc", startedAtUtc));
        await JobDatabaseFixture.ExecuteAsync(
            connectionString,
            "INSERT INTO job_runs (created_at_utc, job_name, started_at_utc, status, processed_count, failed_count, host_name) VALUES (@startedAtUtc, 'BackfillJob', @startedAtUtc, 'Running', 0, 0, 'recycled')",
            ("@startedAtUtc", startedAtUtc));
        var job = ScriptedJob.Completing("BackfillJob");
        await using var harness = new DatabaseJobRunnerHarness(connectionString, [job]);

        var report = await harness.Runner.RunCallAsync(null, CancellationToken.None);

        Assert.Equal("BackfillJob", Assert.Single(report.Steps).JobName);
        var context = Assert.Single(job.Contexts);
        Assert.Equal("page=5", context.SavedState);
        Assert.Equal(MySqlJobRunRecorder.AbandonedErrorText, await JobDatabaseFixture.ScalarAsync(connectionString, "SELECT error_text FROM job_runs WHERE host_name = 'recycled' AND status = 'Failed' AND finished_at_utc IS NOT NULL"));
        Assert.Contains(harness.Logs.Entries, entry => entry.Message.Contains("abandoned", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_failed_step_keeps_the_saved_state_and_counts_the_failure()
    {
        var connectionString = await database.CreateDatabaseAsync();
        await JobDatabaseFixture.ExecuteAsync(
            connectionString,
            "INSERT INTO job_state (job_name, saved_state, has_pending_work, consecutive_failure_count, created_at_utc, updated_at_utc, last_step_finished_at_utc) "
            + "VALUES ('BrokenJob', 'page=3', 1, 1, @nowUtc, @nowUtc, @nowUtc)",
            ("@nowUtc", DateTime.UtcNow.AddMinutes(-5)));
        await using var harness = new DatabaseJobRunnerHarness(connectionString, [ScriptedJob.Failing("BrokenJob")]);

        var report = await harness.Runner.RunCallAsync(null, CancellationToken.None);

        Assert.Equal(JobRunStatusNames.Failed, Assert.Single(report.Steps).Status);
        Assert.Equal("page=3", await JobDatabaseFixture.ScalarAsync(connectionString, "SELECT saved_state FROM job_state WHERE job_name = 'BrokenJob'"));
        Assert.Equal(2, await JobDatabaseFixture.ScalarAsync(connectionString, "SELECT consecutive_failure_count FROM job_state WHERE job_name = 'BrokenJob'"));
        Assert.Contains("InvalidOperationException", (string?)await JobDatabaseFixture.ScalarAsync(connectionString, "SELECT error_text FROM job_runs WHERE job_name = 'BrokenJob'"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_missing_job_state_table_gives_a_clear_error()
    {
        var connectionString = await database.CreateDatabaseAsync(withJobState: false);
        await using var harness = new DatabaseJobRunnerHarness(connectionString, [ScriptedJob.Completing("AlphaJob")]);

        var report = await harness.Runner.RunCallAsync(null, CancellationToken.None);

        Assert.Equal(JobRunCallOutcome.TableMissing, report.Outcome);
        Assert.Contains("The table job_state does not exist.", report.Message, StringComparison.Ordinal);
        Assert.Contains(harness.Logs.Entries, entry => entry.Level == Microsoft.Extensions.Logging.LogLevel.Error && entry.Message.Contains("job_state", StringComparison.Ordinal));
        await using var lease = await harness.Lock.TryAcquireAsync(CancellationToken.None);
        Assert.NotNull(lease);
    }

    [Fact]
    public async Task A_missing_job_runs_table_gives_a_clear_error()
    {
        var connectionString = await database.CreateDatabaseAsync(withJobRuns: false);
        await using var harness = new DatabaseJobRunnerHarness(connectionString, [ScriptedJob.Completing("AlphaJob")]);

        var report = await harness.Runner.RunCallAsync(null, CancellationToken.None);

        Assert.Equal(JobRunCallOutcome.TableMissing, report.Outcome);
        Assert.Contains("The table job_runs does not exist.", report.Message, StringComparison.Ordinal);
    }

    private static async Task<IAsyncDisposable?> WaitForLockAsync(IJobRunLock runLock)
    {
        // The server frees the lock as soon as it has processed the KILL; a busy runner can take seconds to get there.
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < deadline)
        {
            var lease = await runLock.TryAcquireAsync(CancellationToken.None);
            if (lease is not null)
            {
                return lease;
            }

            await Task.Delay(100);
        }

        return null;
    }
}
