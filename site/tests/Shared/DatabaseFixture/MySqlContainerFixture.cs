using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using Testcontainers.MySql;
using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Testing;

/// <summary>
/// One MySQL 8.4 container for a test assembly (architecture section 12). It is started like shared hosting:
/// <c>LOAD DATA LOCAL INFILE</c> is off (TECH-3) and the server uses <c>utf8mb4</c> with <c>utf8mb4_0900_ai_ci</c>.
/// All migrations are applied once when the container has started.
/// </summary>
public class MySqlContainerFixture : IAsyncLifetime
{
    public const string Image = "mysql:8.4";
    public const string DatabaseName = "virtualeconomyindex";

    private const string RootPassword = "database-fixture";

    private readonly MySqlContainer container = new MySqlBuilder(Image)
        .WithDatabase(DatabaseName)
        .WithUsername("root")
        .WithPassword(RootPassword)
        .WithCommand(
            "--local-infile=0",
            "--character-set-server=utf8mb4",
            "--collation-server=utf8mb4_0900_ai_ci")
        .Build();

    public StatementCountingInterceptor StatementCounter { get; } = new();

    /// <summary>The connection string of the container database; valid after <see cref="InitializeAsync"/>.</summary>
    public string ConnectionString => container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await container.StartAsync();

        await using (var context = CreateContext())
        {
            await context.Database.MigrateAsync();
        }

        await AfterMigrationsAsync();
        StatementCounter.Reset();
    }

    public async Task DisposeAsync()
    {
        await container.DisposeAsync();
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
