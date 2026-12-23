using System.Collections.Frozen;
using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Api.Keys;

/// <summary>
/// The valid keys by hash, held in memory: a request with an invented key never reaches the database. The list is read again when it is
/// older than <see cref="ApiKeyOptions.KeyListSeconds"/>, and at once after a change on the account page.
/// </summary>
public sealed class ApiKeyDirectory(MySqlDataSource dataSource, IOptions<ApiKeyOptions> options, TimeProvider timeProvider) : IDisposable
{
    private const string Statement = "SELECT key_hash, identifier FROM api_keys WHERE revoked_at_utc IS NULL";

    private readonly SemaphoreSlim reading = new(1, 1);
    private volatile State? state;

    /// <summary>The identifier of the key, or null when there is no such key. Throws when the list was never read and the database is away.</summary>
    public async Task<long?> FindAsync(string key, CancellationToken cancellationToken)
    {
        if (!ApiKeyText.IsWellFormed(key))
        {
            return null;
        }

        var current = state;
        if (current is null || timeProvider.GetElapsedTime(current.ReadTimestamp) > TimeSpan.FromSeconds(options.Value.KeyListSeconds))
        {
            current = await ReadAsync(current, cancellationToken);
        }

        return current.Keys.TryGetValue(ApiKeyText.Hash(key), out var identifier) ? identifier : null;
    }

    public void Forget() => state = null;

    public void Dispose() => reading.Dispose();

    private async Task<State> ReadAsync(State? known, CancellationToken cancellationToken)
    {
        await reading.WaitAsync(cancellationToken);
        try
        {
            if (state is { } newer && newer != known)
            {
                return newer;
            }

            var keys = new Dictionary<string, long>(StringComparer.Ordinal);
            var timestamp = timeProvider.GetTimestamp();
            try
            {
                await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
                await using var command = connection.CreateCommand();
                command.CommandText = Statement;
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                {
                    keys[reader.GetString(0)] = reader.GetInt64(1);
                }
            }
            catch (MySqlException) when (known is not null)
            {
                // The keys known so far keep working while the database is away.
                return known;
            }

            var read = new State(keys.ToFrozenDictionary(StringComparer.Ordinal), timestamp);
            state = read;
            return read;
        }
        finally
        {
            reading.Release();
        }
    }

    private sealed record State(FrozenDictionary<string, long> Keys, long ReadTimestamp);
}
