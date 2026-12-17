using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Web.Hosting;

/// <summary>
/// Checks that the database answers within <see cref="Timeout"/> and that no migration is pending (decision HOST-7,
/// architecture section 3.8). Used by <c>GET /health</c>.
/// </summary>
public sealed partial class DatabaseHealthProbe(IServiceScopeFactory scopeFactory, TimeProvider timeProvider, ILogger<DatabaseHealthProbe> logger)
{
    /// <summary>The time the database has to answer (architecture section 3.8).</summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(2);

    /// <summary>Returns null when healthy, otherwise the reason it is not.</summary>
    public async Task<string?> FindProblemAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);
        try
        {
            var pendingMigrationCount = await CountPendingMigrationsAsync(timeout.Token)
                .WaitAsync(Timeout, timeProvider, cancellationToken)
                .ConfigureAwait(false);
            return pendingMigrationCount == 0 ? null : $"{pendingMigrationCount} database migrations are pending.";
        }
        catch (Exception exception) when (exception is TimeoutException || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            LogDatabaseTimedOut(logger, Timeout.TotalSeconds);
            return $"The database did not answer within {Timeout.TotalSeconds} seconds.";
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogDatabaseUnreachable(logger, exception);
            return "The database could not be reached.";
        }
    }

    private async Task<int> CountPendingMigrationsAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var pendingMigrations = await context.Database.GetPendingMigrationsAsync(cancellationToken).ConfigureAwait(false);
        return pendingMigrations.Count();
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Warning, Message = "Health check: the database did not answer within {TimeoutSeconds} seconds.")]
    private static partial void LogDatabaseTimedOut(ILogger logger, double timeoutSeconds);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "Health check: the database could not be reached.")]
    private static partial void LogDatabaseUnreachable(ILogger logger, Exception exception);
}
