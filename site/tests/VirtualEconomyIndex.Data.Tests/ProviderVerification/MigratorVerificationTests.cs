using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MySqlConnector;
using VirtualEconomyIndex.Data.Composition.Commands;
using VirtualEconomyIndex.Data.Composition.Migration;
using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Data.Tests.ProviderVerification;

/// <summary>Verification (a): migrations apply on MySQL 8.4 under the migration lock, also when two runs start at once.</summary>
[Collection(MySqlContainerDefinition.Name)]
[Trait("Category", "Integration")]
public sealed class MigratorVerificationTests(MySqlContainerFixture fixture)
{
    [Fact]
    public async Task The_production_registration_migrates_an_empty_database()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var services = MigrationServices.Build(connectionString);

        var appliedCount = await DatabaseMigrator.RunAsync(services, CancellationToken.None);

        Assert.Equal(ProductionMigrationCount(services), appliedCount);
        Assert.Equal(1, await DatabaseQueries.CountTablesAsync(connectionString, "__EFMigrationsHistory"));
    }

    [Fact]
    public async Task Migrations_apply_on_an_empty_database_and_a_second_run_applies_none()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var services = MigrationServices.BuildWithProbeMigrations(connectionString, new PostMigrationStepRecorder());

        var firstCount = await DatabaseMigrator.RunAsync(services, CancellationToken.None);
        var secondCount = await DatabaseMigrator.RunAsync(services, CancellationToken.None);

        Assert.Equal(2, firstCount);
        Assert.Equal(0, secondCount);
        Assert.Equal(1, await DatabaseQueries.CountColumnsAsync(connectionString, ProbeMigrationCreateTable.TableName, ProbeMigrationAddColumn.ColumnName));
        Assert.Equal(2, await DatabaseQueries.CountMigrationHistoryRowsAsync(connectionString));
    }

    [Fact]
    public async Task Two_concurrent_runs_apply_every_migration_once()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var recorder = new PostMigrationStepRecorder();
        await using var services = MigrationServices.BuildWithProbeMigrations(connectionString, recorder);

        var counts = await Task.WhenAll(
            Task.Run(() => DatabaseMigrator.RunAsync(services, CancellationToken.None)),
            Task.Run(() => DatabaseMigrator.RunAsync(services, CancellationToken.None)));

        Assert.Equal([0, 2], counts.Order());
        Assert.Equal(2, await DatabaseQueries.CountMigrationHistoryRowsAsync(connectionString));
        Assert.Equal(1, await DatabaseQueries.CountTablesAsync(connectionString, ProbeMigrationCreateTable.TableName));
        Assert.Equal(6, recorder.ExecutedStepNames.Count);
    }

    [Fact]
    public async Task Post_migration_steps_run_by_order_then_type_name()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var recorder = new PostMigrationStepRecorder();
        await using var services = MigrationServices.BuildWithProbeMigrations(connectionString, recorder);

        await DatabaseMigrator.RunAsync(services, CancellationToken.None);

        Assert.Equal([nameof(OrderProbeStepGamma), nameof(OrderProbeStepAlpha), nameof(OrderProbeStepBeta)], recorder.ExecutedStepNames);
    }

    [Fact]
    public async Task The_lock_is_named_after_the_database_and_released_after_the_run()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var databaseName = new MySqlConnectionStringBuilder(connectionString).Database;
        await using var services = MigrationServices.Build(connectionString);

        await DatabaseMigrator.RunAsync(services, CancellationToken.None);

        Assert.Equal(databaseName + ":migrations", DatabaseMigrator.GetLockName(databaseName));
        Assert.Equal(1, await DatabaseQueries.ScalarAsync(
            connectionString, "SELECT IS_FREE_LOCK(@lockName)", ("@lockName", DatabaseMigrator.GetLockName(databaseName))));
    }

    [Fact]
    public async Task A_run_waits_while_another_session_holds_the_lock()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var lockName = DatabaseMigrator.GetLockName(new MySqlConnectionStringBuilder(connectionString).Database);
        await using var services = MigrationServices.Build(connectionString);
        await using var holder = new MySqlConnection(connectionString);
        await holder.OpenAsync();
        await using (var take = new MySqlCommand("SELECT GET_LOCK(@lockName, 0)", holder))
        {
            take.Parameters.AddWithValue("@lockName", lockName);
            Assert.Equal(1L, Convert.ToInt64(await take.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture));
        }

        var run = DatabaseMigrator.RunAsync(services, CancellationToken.None);
        await WaitUntilASessionWaitsForTheLockAsync(connectionString, run);
        Assert.False(run.IsCompleted);
        Assert.Equal(0, await DatabaseQueries.CountTablesAsync(connectionString, "__EFMigrationsHistory"));

        await using (var release = new MySqlCommand("SELECT RELEASE_LOCK(@lockName)", holder))
        {
            release.Parameters.AddWithValue("@lockName", lockName);
            await release.ExecuteScalarAsync();
        }

        Assert.Equal(ProductionMigrationCount(services), await run.WaitAsync(TimeSpan.FromSeconds(60)));
        Assert.Equal(1, await DatabaseQueries.CountTablesAsync(connectionString, "__EFMigrationsHistory"));
    }

    [Fact]
    public async Task The_migrate_command_applies_migrations_and_returns_zero()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Configuration.AddConfiguration(MigrationServices.CreateConfiguration(connectionString));
        builder.Services.AddLogging();
        builder.Services.AddDatabase(builder.Configuration);
        builder.Services.AddMigrateHostCommand(builder.Configuration);
        using var host = builder.Build();

        var exitCode = await HostCommandRunner.TryRunAsync(host, ["--migrate"]);

        Assert.Equal(0, exitCode);
        Assert.Equal(1, await DatabaseQueries.CountTablesAsync(connectionString, "__EFMigrationsHistory"));
    }

    [Fact]
    public async Task The_migrate_command_returns_one_when_the_database_cannot_be_reached()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Configuration.AddConfiguration(MigrationServices.CreateConfiguration(ClosedPortConnectionString()));
        builder.Services.AddLogging();
        builder.Services.AddDatabase(builder.Configuration);
        builder.Services.AddMigrateHostCommand(builder.Configuration);
        using var host = builder.Build();

        Assert.Equal(1, await HostCommandRunner.TryRunAsync(host, ["--migrate"]));
    }

    [Fact]
    public async Task Migrate_at_start_does_nothing_when_switched_off()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var app = BuildWebApplication(connectionString, migrateAtStart: false, new CapturingLoggerProvider());

        await app.MigrateDatabaseAtStartAsync();

        Assert.Equal(0, await DatabaseQueries.CountTablesAsync(connectionString, "__EFMigrationsHistory"));
    }

    [Fact]
    public async Task Migrate_at_start_migrates_when_switched_on()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        await using var app = BuildWebApplication(connectionString, migrateAtStart: true, new CapturingLoggerProvider());

        await app.MigrateDatabaseAtStartAsync();

        Assert.Equal(1, await DatabaseQueries.CountTablesAsync(connectionString, "__EFMigrationsHistory"));
    }

    [Fact]
    public async Task Migrate_at_start_logs_critical_and_rethrows_on_failure()
    {
        var loggerProvider = new CapturingLoggerProvider();
        await using var app = BuildWebApplication(ClosedPortConnectionString(), migrateAtStart: true, loggerProvider);

        await Assert.ThrowsAsync<MySqlException>(() => app.MigrateDatabaseAtStartAsync());

        Assert.Contains(loggerProvider.Entries, entry => entry.Level == LogLevel.Critical && entry.Exception is MySqlException);
    }

    private static string ClosedPortConnectionString()
    {
        // Port 1 on the loopback address is closed: the connection is refused at once.
        return MySqlContainerFixture.BuildConnectionString("127.0.0.1", 1, "unreachable") + ";Connection Timeout=5";
    }

    private static WebApplication BuildWebApplication(string connectionString, bool migrateAtStart, CapturingLoggerProvider loggerProvider)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration.AddConfiguration(MigrationServices.CreateConfiguration(connectionString, migrateAtStart));
        builder.Logging.AddProvider(loggerProvider);
        builder.Services.AddDatabase(builder.Configuration);
        return builder.Build();
    }

    // The number of migrations in the production assembly: 0 before the first DAT migration, then one per migration.
    private static int ProductionMigrationCount(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>().Database.GetMigrations().Count();
    }

    /// <summary>
    /// Waits until the migrator's session is blocked in <c>GET_LOCK</c> on the server, instead of a fixed delay that a slow
    /// runner can outlast or fall short of. Fails when the run ends first or nothing waits within 60 seconds.
    /// </summary>
    private static async Task WaitUntilASessionWaitsForTheLockAsync(string connectionString, Task run)
    {
        var databaseName = new MySqlConnectionStringBuilder(connectionString).Database;
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (DateTime.UtcNow < deadline)
        {
            if (run.IsCompleted)
            {
                await run;
                Assert.Fail("The migration run finished while another session held the lock.");
            }

            var waiting = await DatabaseQueries.ScalarAsync(
                connectionString,
                "SELECT COUNT(*) FROM information_schema.processlist WHERE db = @databaseName AND info LIKE 'SELECT GET_LOCK%'",
                ("@databaseName", databaseName));
            if (waiting > 0)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(100));
        }

        Assert.Fail("No session waited for the migration lock within 60 seconds.");
    }
}
