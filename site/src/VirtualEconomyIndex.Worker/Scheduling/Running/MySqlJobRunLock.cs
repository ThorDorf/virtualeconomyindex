using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Worker.Scheduling.Running;

/// <summary>
/// <see cref="IJobRunLock"/> on <c>GET_LOCK('&lt;database&gt;:jobs:run', 0)</c> (architecture sections 2.4 and 4.1). Named
/// locks are server-wide on the shared simply.com server, so the name starts with the database name; a name longer than
/// MySQL's 64 characters is replaced by its SHA-256 hash in hexadecimal. The lock is taken on a dedicated connection
/// outside the pool that stays open for the whole call, so a recycle or a crash closes it and MySQL frees the lock.
/// </summary>
public sealed class MySqlJobRunLock(IConfiguration configuration) : IJobRunLock
{
    /// <summary>The longest lock name MySQL accepts.</summary>
    public const int MaximumLockNameLength = 64;

    public const string LockNameSuffix = ":jobs:run";

    public async Task<IAsyncDisposable?> TryAcquireAsync(CancellationToken cancellationToken)
    {
        var connectionStringBuilder = new MySqlConnectionStringBuilder(DatabaseConnectionString.Read(configuration))
        {
            Pooling = false,
        };
        var lockName = BuildLockName(connectionStringBuilder.Database);

        var connection = new MySqlConnection(connectionStringBuilder.ConnectionString);
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT GET_LOCK(@lockName, 0)";
            command.Parameters.AddWithValue("@lockName", lockName);
            var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            if (result is null or DBNull || Convert.ToInt64(result, System.Globalization.CultureInfo.InvariantCulture) != 1)
            {
                await connection.DisposeAsync().ConfigureAwait(false);
                return null;
            }

            return new MySqlJobRunLockLease(connection, lockName);
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary><c>&lt;database&gt;:jobs:run</c>, or its lower-case hexadecimal SHA-256 hash when that is longer than 64 characters.</summary>
    public static string BuildLockName(string databaseName)
    {
        ArgumentNullException.ThrowIfNull(databaseName);

        var lockName = databaseName + LockNameSuffix;
        return lockName.Length <= MaximumLockNameLength
            ? lockName
            : Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(lockName)));
    }
}
