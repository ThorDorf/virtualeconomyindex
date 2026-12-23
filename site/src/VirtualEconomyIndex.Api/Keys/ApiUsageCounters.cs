using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Data.Writers;

namespace VirtualEconomyIndex.Api.Keys;

/// <summary>
/// Counts the requests of every key per day, and those without a key together. The numbers of today are held in memory, so a request costs
/// no statement; they go to the database with the first request after the interval and when the application stops (there is no timer on
/// the shared host, decision TECH-4).
/// </summary>
public sealed partial class ApiUsageCounters
{
    /// <summary>The keys in <c>visit_counters</c> for requests without a key.</summary>
    public const string WithoutKeySource = "ApiWithoutKey";

    public const string WithoutKeyRefusedSource = "ApiWithoutKeyRefused";

    private const string TodayStatement = "SELECT request_count FROM api_usage_counters WHERE api_key_identifier = @key AND usage_date = @day";

    // A key can be gone with its account by the time its counts are written; then nothing is inserted.
    private const string WriteStatement = """
        INSERT INTO api_usage_counters (api_key_identifier, usage_date, request_count, rejected_count)
        SELECT identifier, @day, @accepted, @rejected FROM api_keys WHERE identifier = @key
        ON DUPLICATE KEY UPDATE request_count = request_count + @accepted, rejected_count = rejected_count + @rejected;
        UPDATE api_keys SET last_used_on = @day WHERE identifier = @key AND (last_used_on IS NULL OR last_used_on < @day);
        """;

    private readonly ConcurrentDictionary<(long Key, DateOnly Day), Count> todays = new();
    private readonly ConcurrentDictionary<(long? Key, DateOnly Day), Count> pending = new();
    private readonly MySqlDataSource dataSource;
    private readonly IServiceScopeFactory scopeFactory;
    private readonly IOptions<ApiKeyOptions> options;
    private readonly TimeProvider timeProvider;
    private readonly ILogger<ApiUsageCounters> logger;
    private long lastWriteTimestamp;
    private int isWriting;

    public ApiUsageCounters(
        MySqlDataSource dataSource,
        IServiceScopeFactory scopeFactory,
        IOptions<ApiKeyOptions> options,
        TimeProvider timeProvider,
        IHostApplicationLifetime lifetime,
        ILogger<ApiUsageCounters> logger)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(lifetime);
        (this.dataSource, this.scopeFactory, this.options, this.timeProvider, this.logger) = (dataSource, scopeFactory, options, timeProvider, logger);
        lastWriteTimestamp = timeProvider.GetTimestamp();
        lifetime.ApplicationStopping.Register(() => WriteAsync().Wait(TimeSpan.FromSeconds(10)));
    }

    private DateOnly Today => DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

    /// <summary>Counts a request, unless the key has used up its day. The number left is negative then.</summary>
    public async Task<ApiUsageTicket> TakeAsync(long? key, CancellationToken cancellationToken)
    {
        var day = Today;
        if (key is not { } identifier)
        {
            Interlocked.Increment(ref Pending(null, day).Accepted);
            return new ApiUsageTicket(null, day, 0);
        }

        var left = options.Value.RequestsPerDay - Interlocked.Increment(ref (await TodayAsync(identifier, day, cancellationToken)).Accepted);
        var ticket = new ApiUsageTicket(key, day, left);
        Interlocked.Increment(ref Pending(key, day).Accepted);
        if (left < 0)
        {
            Refuse(ticket);
        }

        return ticket;
    }

    /// <summary>Moves a counted request to the refused ones, which do not use up the day.</summary>
    public void Refuse(ApiUsageTicket ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        var count = Pending(ticket.Key, ticket.Day);
        Interlocked.Decrement(ref count.Accepted);
        Interlocked.Increment(ref count.Rejected);
        if (ticket.Key is { } key && todays.TryGetValue((key, ticket.Day), out var today))
        {
            Interlocked.Decrement(ref today.Accepted);
        }
    }

    /// <summary>What the key has used today, with the requests that are not in the database yet.</summary>
    public async Task<long> UsedTodayAsync(long key, CancellationToken cancellationToken) =>
        Interlocked.Read(ref (await TodayAsync(key, Today, cancellationToken)).Accepted);

    /// <summary>Starts a write that nobody waits for when the interval has passed.</summary>
    public void WriteWhenDue()
    {
        if (timeProvider.GetElapsedTime(Interlocked.Read(ref lastWriteTimestamp)) >= TimeSpan.FromSeconds(options.Value.UsageFlushSeconds))
        {
            _ = Task.Run(WriteAsync);
        }
    }

    public async Task WriteAsync()
    {
        if (Interlocked.CompareExchange(ref isWriting, 1, 0) != 0)
        {
            return;
        }

        try
        {
            Interlocked.Exchange(ref lastWriteTimestamp, timeProvider.GetTimestamp());
            foreach (var ((key, day), count) in pending)
            {
                await WriteOneAsync(key, day, count);
            }

            var today = Today;
            foreach (var entry in todays.Keys.Where(entry => entry.Day < today))
            {
                todays.TryRemove(entry, out _);
            }
        }
        finally
        {
            Interlocked.Exchange(ref isWriting, 0);
        }
    }

    private Count Pending(long? key, DateOnly day) => pending.GetOrAdd((key, day), static _ => new Count());

    private async Task WriteOneAsync(long? key, DateOnly day, Count count)
    {
        var accepted = Interlocked.Exchange(ref count.Accepted, 0);
        var rejected = Interlocked.Exchange(ref count.Rejected, 0);
        if (accepted == 0 && rejected == 0)
        {
            // Nothing is counted for a past day any more.
            if (day < Today)
            {
                pending.TryRemove((key, day), out _);
            }

            return;
        }

        try
        {
            if (key is null)
            {
                using var scope = scopeFactory.CreateScope();
                var writer = scope.ServiceProvider.GetRequiredService<IVisitCounterWriter>();
                await writer.AddAsync(day, WithoutKeySource, accepted, CancellationToken.None);
                accepted = 0;
                await writer.AddAsync(day, WithoutKeyRefusedSource, rejected, CancellationToken.None);
                return;
            }

            await using var connection = await dataSource.OpenConnectionAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = WriteStatement;
            command.Parameters.AddWithValue("@key", key);
            command.Parameters.AddWithValue("@day", day.ToDateTime(TimeOnly.MinValue));
            command.Parameters.AddWithValue("@accepted", accepted);
            command.Parameters.AddWithValue("@rejected", rejected);
            await command.ExecuteNonQueryAsync();
        }
#pragma warning disable CA1031 // Whatever went wrong, the counts wait for the next write and no request fails.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            Interlocked.Add(ref count.Accepted, accepted);
            Interlocked.Add(ref count.Rejected, rejected);
            LogNotWritten(logger, exception);
        }
    }

    private async Task<Count> TodayAsync(long key, DateOnly day, CancellationToken cancellationToken)
    {
        if (todays.TryGetValue((key, day), out var known))
        {
            return known;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = TodayStatement;
        command.Parameters.AddWithValue("@key", key);
        command.Parameters.AddWithValue("@day", day.ToDateTime(TimeOnly.MinValue));
        var stored = await command.ExecuteScalarAsync(cancellationToken) is long count ? count : 0;
        return todays.GetOrAdd((key, day), new Count { Accepted = stored });
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The use of the data interface could not be written. It is tried again with the next write.")]
    private static partial void LogNotWritten(ILogger logger, Exception exception);

    private sealed class Count
    {
        public long Accepted;

        public long Rejected;
    }
}
