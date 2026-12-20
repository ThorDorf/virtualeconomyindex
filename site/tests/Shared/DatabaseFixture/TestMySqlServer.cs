using MySqlConnector;
using Testcontainers.MySql;

namespace VirtualEconomyIndex.Testing;

/// <summary>
/// The one MySQL 8.4 container of a test process (architecture section 12). Every fixture creates its own database on it
/// with <see cref="CreateDatabaseAsync"/>, so tests do not see each other's tables, and only one container starts per
/// test assembly. The server is started like shared hosting where it matters to the application
/// (<c>LOAD DATA LOCAL INFILE</c> off, decision TECH-3; <c>utf8mb4</c> with <c>utf8mb4_0900_ai_ci</c>). Its data lives
/// in memory and is never flushed to disk, because a test server does not need to survive a crash.
/// The container is removed by the Testcontainers resource reaper when the test process ends.
/// </summary>
public static class TestMySqlServer
{
    public const string Image = "mysql:8.4";

    private const string RootPassword = "test-server";

    private static readonly Lazy<Task<MySqlContainer>> Server = new(StartAsync, LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>
    /// Creates an empty database named <paramref name="namePrefix"/> plus a unique suffix and returns its connection
    /// string, written with the keys of the production connection string (<c>Server</c>, <c>Port</c>, <c>Database</c>,
    /// <c>User ID</c>, <c>Password</c>).
    /// </summary>
    public static async Task<string> CreateDatabaseAsync(string namePrefix)
    {
        ArgumentException.ThrowIfNullOrEmpty(namePrefix);

        var databaseName = namePrefix + "_" + Guid.NewGuid().ToString("N")[..12];
        await ExecuteAsync(
            await GetServerConnectionStringAsync(),
            $"CREATE DATABASE `{databaseName}` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci");
        var container = await Server.Value;
        return BuildConnectionString(container.Hostname, container.GetMappedPublicPort(MySqlBuilder.MySqlPort), databaseName);
    }

    /// <summary>Drops the database of a connection string from <see cref="CreateDatabaseAsync"/>, to keep the server's memory small.</summary>
    public static async Task DropDatabaseAsync(string connectionString)
    {
        var databaseName = new MySqlConnectionStringBuilder(connectionString).Database;
        await ExecuteAsync(await GetServerConnectionStringAsync(), $"DROP DATABASE IF EXISTS `{databaseName.Replace("`", "``", StringComparison.Ordinal)}`");
    }

    /// <summary>A connection string to the server with no database selected, as the root user.</summary>
    public static async Task<string> GetServerConnectionStringAsync()
    {
        var container = await Server.Value;
        return BuildConnectionString(container.Hostname, container.GetMappedPublicPort(MySqlBuilder.MySqlPort), databaseName: null);
    }

    /// <summary>The same form of connection string for any server, for example a closed port.</summary>
    public static string BuildConnectionString(string server, int port, string? databaseName)
    {
        var connectionString = $"Server={server};Port={port};User ID=root;Password={RootPassword}";
        return databaseName is null ? connectionString : connectionString + $";Database={databaseName}";
    }

    private static async Task<MySqlContainer> StartAsync()
    {
        var container = new MySqlBuilder(Image)
            .WithUsername("root")
            .WithPassword(RootPassword)
            .WithCommand(
                "--local-infile=0",
                "--character-set-server=utf8mb4",
                "--collation-server=utf8mb4_0900_ai_ci",
                "--max-connections=2000",
                "--table-definition-cache=20000",
                "--table-open-cache=20000",
                "--skip-log-bin",
                "--innodb-flush-log-at-trx-commit=0",
                "--innodb-doublewrite=OFF",
                "--innodb-flush-method=nosync")
            .WithTmpfsMount("/var/lib/mysql")
            .Build();
        await container.StartAsync();
        return container;
    }

    private static async Task ExecuteAsync(string connectionString, string commandText)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
#pragma warning disable CA2100 // The database names are generated here or read from a connection string this class made.
        await using var command = new MySqlCommand(commandText, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }
}
