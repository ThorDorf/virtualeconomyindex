using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Scheduling.Running;

/// <summary>A held <c>jobs:run</c> lock. Disposing releases it with <c>RELEASE_LOCK</c> and closes the connection.</summary>
internal sealed class MySqlJobRunLockLease(MySqlConnection connection, string lockName) : IAsyncDisposable
{
    private int disposed;

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref disposed, 1) == 1)
        {
            return;
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT RELEASE_LOCK(@lockName)";
            command.Parameters.AddWithValue("@lockName", lockName);
            await command.ExecuteScalarAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch (MySqlException)
        {
            // The connection is gone; MySQL has freed the lock with it.
        }
        catch (InvalidOperationException)
        {
            // The connection was closed; MySQL has freed the lock with it.
        }
        finally
        {
            await connection.DisposeAsync().ConfigureAwait(false);
        }
    }
}
