using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.ProviderVerification;

/// <summary>
/// The provider verification tests' view of the test process's MySQL 8.4 server (<see cref="TestMySqlServer"/>,
/// architecture section 2.4). Every test creates its own database with <see cref="CreateDatabaseAsync"/>, so tests do not
/// see each other's tables.
/// </summary>
public sealed class MySqlContainerFixture
{
    public const string Image = TestMySqlServer.Image;

    /// <summary>
    /// Creates an empty database and returns its connection string, written with the keys of the production connection
    /// string (<c>Server</c>, <c>Port</c>, <c>Database</c>, <c>User ID</c>, <c>Password</c>).
    /// </summary>
#pragma warning disable CA1822 // An instance member, so the tests keep calling it on their collection fixture.
    public Task<string> CreateDatabaseAsync() => TestMySqlServer.CreateDatabaseAsync("verification");
#pragma warning restore CA1822

    /// <summary>The same form of connection string for any server, for example a closed port.</summary>
    public static string BuildConnectionString(string server, int port, string databaseName)
    {
        return TestMySqlServer.BuildConnectionString(server, port, databaseName);
    }
}
