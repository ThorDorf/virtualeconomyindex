using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Data.Composition.Migration;

/// <summary>
/// Applies pending migrations and the post-migration steps (data model section 6, architecture section 9.1).
/// One process at a time: the run holds the MySQL named lock <c>&lt;database&gt;:migrations</c> on a dedicated
/// <c>MySqlConnector</c> connection (the lock name starts with the database name because named locks are server-wide
/// on the shared server).
/// </summary>
public static partial class DatabaseMigrator
{
    /// <summary>Seconds <c>GET_LOCK</c> waits for another process to finish migrating.</summary>
    public const int LockTimeoutSeconds = 120;

    public const string LockNameSuffix = ":migrations";

    /// <summary>
    /// Takes the migration lock, applies every pending migration of <see cref="VirtualEconomyIndexDbContext"/>, runs every
    /// <see cref="IPostMigrationStep"/> by order then type name, releases the lock and returns the number of migrations
    /// applied. Throws <see cref="TimeoutException"/> when the lock is not granted within <see cref="LockTimeoutSeconds"/>.
    /// </summary>
    public static async Task<int> RunAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(services);

        await using var scope = services.CreateAsyncScope();
        var scopedServices = scope.ServiceProvider;
        var logger = CreateLogger(scopedServices);
        var dataSource = scopedServices.GetRequiredService<MySqlDataSource>();

        await using var lockConnection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var lockName = GetLockName(lockConnection.Database);
        await AcquireLockAsync(lockConnection, lockName, cancellationToken).ConfigureAwait(false);
        try
        {
            var context = scopedServices.GetRequiredService<VirtualEconomyIndexDbContext>();
            var pendingMigrations = (await context.Database.GetPendingMigrationsAsync(cancellationToken).ConfigureAwait(false)).ToList();
            await context.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
            LogMigrationsApplied(logger, pendingMigrations.Count, lockConnection.Database);

            var steps = scopedServices
                .GetServices<IPostMigrationStep>()
                .OrderBy(step => step.Order)
                .ThenBy(step => step.GetType().FullName, StringComparer.Ordinal)
                .ToList();
            foreach (var step in steps)
            {
                await step.ExecuteAsync(cancellationToken).ConfigureAwait(false);
                LogPostMigrationStepCompleted(logger, step.GetType().FullName ?? step.GetType().Name);
            }

            return pendingMigrations.Count;
        }
        finally
        {
            await ReleaseLockAsync(lockConnection, lockName).ConfigureAwait(false);
        }
    }

    /// <summary>The named lock of one database: <c>&lt;database&gt;:migrations</c>.</summary>
    public static string GetLockName(string databaseName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);
        return databaseName + LockNameSuffix;
    }

    private static ILogger CreateLogger(IServiceProvider services)
    {
        var loggerFactory = services.GetService<ILoggerFactory>();
        return loggerFactory?.CreateLogger(typeof(DatabaseMigrator).FullName!) ?? NullLogger.Instance;
    }

    private static async Task AcquireLockAsync(MySqlConnection connection, string lockName, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT GET_LOCK(@lockName, @timeoutSeconds)";
        command.Parameters.AddWithValue("@lockName", lockName);
        command.Parameters.AddWithValue("@timeoutSeconds", LockTimeoutSeconds);
        command.CommandTimeout = LockTimeoutSeconds + 30;

        var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        if (result is null || result is DBNull || Convert.ToInt64(result, System.Globalization.CultureInfo.InvariantCulture) != 1)
        {
            throw new TimeoutException(
                $"The migration lock '{lockName}' was not granted within {LockTimeoutSeconds} seconds; another process is migrating the database.");
        }
    }

    private static async Task ReleaseLockAsync(MySqlConnection connection, string lockName)
    {
        if (connection.State != ConnectionState.Open)
        {
            return;
        }

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT RELEASE_LOCK(@lockName)";
        command.Parameters.AddWithValue("@lockName", lockName);
        await command.ExecuteScalarAsync(CancellationToken.None).ConfigureAwait(false);
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Applied {MigrationCount} migrations to database {DatabaseName}.")]
    private static partial void LogMigrationsApplied(ILogger logger, int migrationCount, string databaseName);

    [LoggerMessage(EventId = 2, Level = LogLevel.Information, Message = "Post-migration step {StepTypeName} completed.")]
    private static partial void LogPostMigrationStepCompleted(ILogger logger, string stepTypeName);
}
