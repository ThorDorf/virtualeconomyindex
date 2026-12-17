using MySqlConnector;
using Testcontainers.MySql;

namespace VirtualEconomyIndex.Data.Tests.ProviderVerification;

/// <summary>
/// One MySQL 8.4 container for the provider verification tests (architecture section 2.4). Every test creates its own
/// database with <see cref="CreateDatabaseAsync"/>, so tests do not see each other's tables.
/// </summary>
public sealed class MySqlContainerFixture : IAsyncLifetime
{
    public const string Image = "mysql:8.4";

    private const string RootPassword = "provider-verification";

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

    /// <summary>
    /// Creates an empty database and returns its connection string, written with the keys of the production connection
    /// string (<c>Server</c>, <c>Port</c>, <c>Database</c>, <c>User ID</c>, <c>Password</c>).
    /// </summary>
    public async Task<string> CreateDatabaseAsync()
    {
        var databaseName = "verification_" + Guid.NewGuid().ToString("N")[..16];
        await using (var connection = new MySqlConnection(container.GetConnectionString()))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // The database name is generated above, not taken from input.
            command.CommandText = $"CREATE DATABASE `{databaseName}` CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci";
#pragma warning restore CA2100
            await command.ExecuteNonQueryAsync();
        }

        return BuildConnectionString(container.Hostname, container.GetMappedPublicPort(MySqlBuilder.MySqlPort), databaseName);
    }

    /// <summary>The same form of connection string for any server, for example a closed port.</summary>
    public static string BuildConnectionString(string server, int port, string databaseName)
    {
        return $"Server={server};Port={port};Database={databaseName};User ID=root;Password={RootPassword}";
    }
}
