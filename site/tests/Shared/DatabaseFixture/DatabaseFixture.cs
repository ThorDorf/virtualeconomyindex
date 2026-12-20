using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Seeding;

namespace VirtualEconomyIndex.Testing;

/// <summary>
/// The fixture of every integration test (architecture section 12): one MySQL container per test assembly, migrated and
/// loaded with the sample data set at <see cref="SampleNowUtc"/>. Tests that write call <see cref="ResetAsync"/> when their
/// class has finished.
/// </summary>
public sealed class DatabaseFixture : MySqlContainerFixture
{
    /// <summary>The moment the sample data is anchored at: 2027-01-01 12:00:00 Coordinated Universal Time.</summary>
    public static readonly DateTime SampleNowUtc = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>Tables that hold migration seed rows and are kept by <see cref="ResetAsync"/>.</summary>
    private static readonly string[] KeptTableNames =
    [
        "games",
        "item_classes",
        "currencies",
        "release_cohorts",
        "operational_flags",
        "__EFMigrationsHistory",
    ];

    private readonly HashSet<string> snapshotTableNamesWithRows = new(StringComparer.OrdinalIgnoreCase);

    private bool snapshotTaken;

    private DateTime unchangedSince = DateTime.MinValue;

    private IConfiguration? sampleConfiguration;

    public DatabaseFixture()
    {
        TimeProvider = new FakeTimeProvider(new DateTimeOffset(SampleNowUtc));
    }

    /// <summary>A fake clock that starts at <see cref="SampleNowUtc"/>. It cannot be set back (a fake clock only moves forward), so a test that needs another time
    /// creates its own <see cref="FakeTimeProvider"/> and registers it in <see cref="CreateServiceProvider"/>.</summary>
    public FakeTimeProvider TimeProvider { get; }

    private string SnapshotDatabaseName => DatabaseName + "_snapshot";

    /// <summary>The configuration of the sample data set (see <see cref="Testing.SampleConfiguration"/>); valid after the container started.</summary>
    public IConfiguration SampleConfiguration =>
        sampleConfiguration ??= Testing.SampleConfiguration.Create(ConnectionString);

    /// <summary>
    /// Builds a service provider with the context (counting its statements in <see cref="MySqlContainerFixture.StatementCounter"/>),
    /// <see cref="MySqlDataSource"/>, the fake <see cref="TimeProvider"/>, logging and <see cref="SampleConfiguration"/>, then
    /// calls <paramref name="configure"/>. Scopes are not validated, so a test may resolve a scoped query from the provider
    /// itself. The caller disposes the provider.
    /// </summary>
    public ServiceProvider CreateServiceProvider(Action<IServiceCollection> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        var services = new ServiceCollection();
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
        services.AddSingleton(SampleConfiguration);
        services.AddSingleton<TimeProvider>(TimeProvider);
        services.AddSingleton(_ => new MySqlDataSourceBuilder(ConnectionString).Build());
        services.AddDbContext<VirtualEconomyIndexDbContext>(options => options
            .UseMySQL(ConnectionString)
            .AddInterceptors(StatementCounter));
        configure(services);
        return services.BuildServiceProvider(validateScopes: false);
    }

    /// <summary>
    /// Empties every table except <c>games</c>, <c>item_classes</c>, <c>currencies</c>, <c>release_cohorts</c> and
    /// <c>operational_flags</c> (foreign key checks off), loads the sample data set again at <see cref="SampleNowUtc"/>.
    /// The sample data is copied back inside the server from the snapshot taken after the first seeding, which gives the
    /// same rows as seeding again in a fraction of the time.
    /// </summary>
    public async Task ResetAsync()
    {
        await using var connection = CreateBulkConnection();
        await connection.OpenAsync();
        var changedTableNames = await ListChangedTableNamesAsync(connection);
        await Execute(connection, "SET FOREIGN_KEY_CHECKS = 0");
        try
        {
            foreach (var tableName in changedTableNames)
            {
                var quotedTableName = Quote(tableName);
                await Execute(connection, $"TRUNCATE TABLE {quotedTableName}");
                if (snapshotTableNamesWithRows.Contains(tableName))
                {
                    await Execute(connection, $"INSERT INTO {quotedTableName} SELECT * FROM {Quote(SnapshotDatabaseName)}.{quotedTableName}");
                }
            }
        }
        finally
        {
            await Execute(connection, "SET FOREIGN_KEY_CHECKS = 1");
        }

        await MarkUnchangedAsync(connection);
        StatementCounter.Reset();
    }

    public override async Task DisposeAsync()
    {
        await base.DisposeAsync();
        if (snapshotTaken)
        {
            await TestMySqlServer.DropDatabaseAsync(new MySqlConnectionStringBuilder(ConnectionString) { Database = SnapshotDatabaseName }.ConnectionString);
        }
    }

    protected override async Task AfterMigrationsAsync()
    {
        await SeedAsync();
        await TakeSnapshotAsync();
    }

    private async Task SeedAsync()
    {
        await using var provider = CreateServiceProvider(services => services.AddSampleData());
        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SampleDataSeeder>().SeedAsync(SampleNowUtc, CancellationToken.None);
    }

    /// <summary>Copies every table that <see cref="ResetAsync"/> empties into a second database on the same server.</summary>
    private async Task TakeSnapshotAsync()
    {
        await using var connection = CreateBulkConnection();
        await connection.OpenAsync();
        await Execute(connection, $"CREATE DATABASE {Quote(SnapshotDatabaseName)} CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci");
        snapshotTaken = true;
        foreach (var tableName in await ListResetTableNamesAsync(connection, DatabaseName))
        {
            var snapshotTableName = $"{Quote(SnapshotDatabaseName)}.{Quote(tableName)}";
            await Execute(connection, $"CREATE TABLE {snapshotTableName} LIKE {Quote(tableName)}");
            await Execute(connection, $"INSERT INTO {snapshotTableName} SELECT * FROM {Quote(tableName)}");
#pragma warning disable CA2100 // Table names come from information_schema, never from a caller.
            await using var countCommand = new MySqlCommand($"SELECT EXISTS (SELECT 1 FROM {snapshotTableName})", connection);
#pragma warning restore CA2100
            if (Convert.ToInt64(await countCommand.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture) == 1)
            {
                snapshotTableNamesWithRows.Add(tableName);
            }
        }
    }

    private static async Task<List<string>> ListResetTableNamesAsync(MySqlConnection connection, string databaseName)
    {
        var tableNames = new List<string>();
        await using var listCommand = new MySqlCommand(
            "SELECT table_name FROM information_schema.tables WHERE table_schema = @databaseName AND table_type = 'BASE TABLE'",
            connection);
        listCommand.Parameters.AddWithValue("@databaseName", databaseName);
        await using var reader = await listCommand.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var tableName = reader.GetString(0);
            if (!KeptTableNames.Contains(tableName, StringComparer.OrdinalIgnoreCase))
            {
                tableNames.Add(tableName);
            }
        }

        return tableNames;
    }

    /// <summary>Remembers the server time, so the next reset restores only the tables written to from then on.</summary>
    private async Task MarkUnchangedAsync(MySqlConnection connection)
    {
        await using var command = new MySqlCommand("SELECT NOW()", connection);
        unchangedSince = (DateTime)(await command.ExecuteScalarAsync())!;
    }

    /// <summary>
    /// The tables <see cref="ResetAsync"/> empties that may differ from the snapshot: written to (<c>UPDATE_TIME</c>) or
    /// recreated by <c>TRUNCATE</c> (<c>CREATE_TIME</c>) in or after the second of the last reset, every table without an
    /// <c>UPDATE_TIME</c> (InnoDB forgets it when the table leaves the table cache) and every partitioned table, because
    /// InnoDB does not report <c>UPDATE_TIME</c> for those.
    /// </summary>
    private async Task<List<string>> ListChangedTableNamesAsync(MySqlConnection connection)
    {
        await Execute(connection, "SET SESSION information_schema_stats_expiry = 0");
        var tableNames = new List<string>();
        await using var listCommand = new MySqlCommand(
            """
            SELECT tables.table_name
            FROM information_schema.tables AS tables
            WHERE tables.table_schema = @databaseName
              AND tables.table_type = 'BASE TABLE'
              AND (tables.update_time IS NULL
                OR tables.update_time >= @unchangedSince
                OR tables.create_time >= @unchangedSince
                OR tables.create_options LIKE '%partitioned%')
            """,
            connection);
        listCommand.Parameters.AddWithValue("@databaseName", DatabaseName);
        listCommand.Parameters.AddWithValue("@unchangedSince", unchangedSince);
        await using var reader = await listCommand.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var tableName = reader.GetString(0);
            if (!KeptTableNames.Contains(tableName, StringComparer.OrdinalIgnoreCase))
            {
                tableNames.Add(tableName);
            }
        }

        return tableNames;
    }

    private static string Quote(string name) => "`" + name.Replace("`", "``", StringComparison.Ordinal) + "`";

    private static async Task Execute(MySqlConnection connection, string commandText)
    {
#pragma warning disable CA2100 // Table names come from information_schema, never from a caller.
        await using var command = new MySqlCommand(commandText, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }
}
