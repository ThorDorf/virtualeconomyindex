using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Testing;

/// <summary>
/// One database on the test process's MySQL 8.4 server (<see cref="TestMySqlServer"/>, architecture section 12), with
/// all migrations applied once when the fixture starts. The class keeps its name from the time every fixture started its
/// own container.
/// </summary>
public class MySqlContainerFixture : IAsyncLifetime
{
    public const string Image = TestMySqlServer.Image;

    private string? connectionString;

    public StatementCountingInterceptor StatementCounter { get; } = new();

    /// <summary>The connection string of the container database; valid after <see cref="InitializeAsync"/>.</summary>
    public string ConnectionString => connectionString ?? throw new InvalidOperationException("The fixture has not started yet.");

    /// <summary>The name of this fixture's database; valid after <see cref="InitializeAsync"/>.</summary>
    public string DatabaseName => new MySqlConnectionStringBuilder(ConnectionString).Database;

    public async Task InitializeAsync()
    {
        connectionString = await TestMySqlServer.CreateDatabaseAsync("virtualeconomyindex");

        await using (var context = CreateContext())
        {
            await context.Database.MigrateAsync();
        }

        await AfterMigrationsAsync();
        StatementCounter.Reset();
    }

    public virtual async Task DisposeAsync()
    {
        if (connectionString is not null)
        {
            await TestMySqlServer.DropDatabaseAsync(connectionString);
        }
    }

    /// <summary>A new context on the container database that counts its statements in <see cref="StatementCounter"/>.</summary>
    public VirtualEconomyIndexDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<VirtualEconomyIndexDbContext>()
            .UseMySQL(ConnectionString)
            .AddInterceptors(StatementCounter)
            .Options;
        return new VirtualEconomyIndexDbContext(options);
    }

    /// <summary>A new, closed <c>MySqlConnector</c> connection for raw SQL and bulk writes; the caller opens and disposes it.</summary>
    public MySqlConnection CreateBulkConnection()
    {
        return new MySqlConnection(ConnectionString);
    }

    /// <summary>Called once after the migrations were applied. Does nothing here; the sample data fixture overrides it.</summary>
    protected virtual Task AfterMigrationsAsync()
    {
        return Task.CompletedTask;
    }
}
