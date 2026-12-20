using MySqlConnector;
using Testcontainers.MySql;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

/// <summary>
/// One MySQL 8.4 container for the job runner integration tests. Every test creates its own database with
/// <see cref="CreateDatabaseAsync"/>; <c>job_runs</c> and <c>job_state</c> are created by hand from data model section 2.6
/// and architecture section 4.1, because their migrations belong to workstream DAT.
/// </summary>
public sealed class JobDatabaseFixture : IAsyncLifetime
{
    public const string Image = "mysql:8.4";

    public const string CreateJobRunsStatement =
        "CREATE TABLE job_runs ("
        + "identifier BIGINT NOT NULL AUTO_INCREMENT PRIMARY KEY, "
        + "created_at_utc DATETIME(6) NOT NULL, "
        + "job_name VARCHAR(100) NOT NULL, "
        + "started_at_utc DATETIME(6) NOT NULL, "
        + "finished_at_utc DATETIME(6) NULL, "
        + "status VARCHAR(32) NOT NULL, "
        + "processed_count INT NOT NULL, "
        + "failed_count INT NOT NULL, "
        + "summary VARCHAR(1000) NULL, "
        + "error_text TEXT NULL, "
        + "host_name VARCHAR(100) NOT NULL, "
        + "INDEX ix_job_runs_job_name_started_at_utc (job_name, started_at_utc))";

    public const string CreateJobStateStatement =
        "CREATE TABLE job_state ("
        + "job_name VARCHAR(100) NOT NULL PRIMARY KEY, "
        + "saved_state TEXT NULL, "
        + "has_pending_work TINYINT(1) NOT NULL, "
        + "current_run_started_at_utc DATETIME(6) NULL, "
        + "last_completed_run_started_at_utc DATETIME(6) NULL, "
        + "last_completed_at_utc DATETIME(6) NULL, "
        + "last_step_started_at_utc DATETIME(6) NULL, "
        + "last_step_finished_at_utc DATETIME(6) NULL, "
        + "remaining_count INT NULL, "
        + "consecutive_failure_count INT NOT NULL, "
        + "last_summary VARCHAR(1000) NULL, "
        + "created_at_utc DATETIME(6) NOT NULL, "
        + "updated_at_utc DATETIME(6) NOT NULL)";

    private const string RootPassword = "job-runner-verification";

    private readonly MySqlContainer container = new MySqlBuilder(Image)
        .WithUsername("root")
        .WithPassword(RootPassword)
        .Build();

    public async Task InitializeAsync()
    {
        await container.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await container.DisposeAsync();
    }

    /// <summary>Creates an empty database with the chosen tables and returns its connection string.</summary>
    public async Task<string> CreateDatabaseAsync(bool withJobRuns = true, bool withJobState = true)
    {
        var databaseName = "jobs_" + Guid.NewGuid().ToString("N")[..16];
        await ExecuteAsync(container.GetConnectionString(), $"CREATE DATABASE `{databaseName}` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci");

        var connectionString = $"Server={container.Hostname};Port={container.GetMappedPublicPort(MySqlBuilder.MySqlPort)};Database={databaseName};User ID=root;Password={RootPassword}";
        if (withJobRuns)
        {
            await ExecuteAsync(connectionString, CreateJobRunsStatement);
        }

        if (withJobState)
        {
            await ExecuteAsync(connectionString, CreateJobStateStatement);
        }

        return connectionString;
    }

    public static async Task ExecuteAsync(string connectionString, string statement, params (string Name, object? Value)[] parameters)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Statements are constants of the tests; values are parameters.
        command.CommandText = statement;
#pragma warning restore CA2100
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }

        await command.ExecuteNonQueryAsync();
    }

    public static async Task<object?> ScalarAsync(string connectionString, string statement, params (string Name, object? Value)[] parameters)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Statements are constants of the tests; values are parameters.
        command.CommandText = statement;
#pragma warning restore CA2100
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }

        return await command.ExecuteScalarAsync();
    }
}
