using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Data.Composition.Hosting;

/// <summary>
/// Writes log entries at or above <c>Logging:Database:MinimumLevel</c> to the <c>application_log</c> table
/// (decision HOST-7, architecture section 9.7), because shared hosting has no console to read.
/// Entries go into a bounded in-memory queue (<c>Logging:Database:QueueCapacity</c>; when it is full the oldest entry
/// is dropped and counted) and one consumer task writes them outside the request that logged them. The provider never
/// logs to itself, never throws, and counts failed writes in <see cref="ApplicationLogStatistics"/>. Dispose flushes the
/// queue for at most <see cref="FlushTimeout"/>.
/// </summary>
public sealed class ApplicationLogLoggerProvider : ILoggerProvider, ISupportExternalScope
{
    /// <summary>The longest time <see cref="Dispose"/> waits for the queue to be written.</summary>
    public static readonly TimeSpan FlushTimeout = TimeSpan.FromSeconds(5);

    private static readonly string[] ExcludedCategoryPrefixes =
    [
        typeof(ApplicationLogLoggerProvider).FullName!,
        typeof(MySqlApplicationLogWriter).FullName!,
        "MySqlConnector",
    ];

    private readonly ApplicationLogLoggerOptions options;
    private readonly IApplicationLogWriter writer;
    private readonly ApplicationLogStatistics statistics;
    private readonly TimeProvider timeProvider;
    private readonly Channel<ApplicationLogEntry> queue;
    private readonly CancellationTokenSource stopping = new();
    private readonly Task consumer;
    private IExternalScopeProvider? scopeProvider;
    private int disposed;

    public ApplicationLogLoggerProvider(
        IOptions<ApplicationLogLoggerOptions> options,
        IApplicationLogWriter writer,
        ApplicationLogStatistics statistics,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(statistics);
        ArgumentNullException.ThrowIfNull(timeProvider);

        this.options = options.Value;
        this.writer = writer;
        this.statistics = statistics;
        this.timeProvider = timeProvider;
        queue = Channel.CreateBounded<ApplicationLogEntry>(
            new BoundedChannelOptions(this.options.QueueCapacity)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = false,
            },
            _ => statistics.RecordDropped());
        consumer = Task.Run(ConsumeAsync);
    }

    /// <summary>The level at or above which entries are queued.</summary>
    public LogLevel MinimumLevel => options.MinimumLevel;

    public ILogger CreateLogger(string categoryName)
    {
        ArgumentNullException.ThrowIfNull(categoryName);
        return IsExcludedCategory(categoryName) ? NullLogger.Instance : new ApplicationLogLogger(this, categoryName);
    }

    public void SetScopeProvider(IExternalScopeProvider scopeProvider)
    {
        this.scopeProvider = scopeProvider;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, 1) == 1)
        {
            return;
        }

        queue.Writer.TryComplete();
        try
        {
            if (!consumer.Wait(FlushTimeout))
            {
                stopping.Cancel();
            }
        }
        catch (AggregateException)
        {
            // The consumer never throws; nothing to report to anyone.
        }

        stopping.Dispose();
    }

    internal IExternalScopeProvider? ScopeProvider => scopeProvider;

    internal DateTime GetUtcNow() => timeProvider.GetUtcNow().UtcDateTime;

    internal bool IsEnabled(LogLevel logLevel)
    {
        return logLevel != LogLevel.None && logLevel >= options.MinimumLevel && Volatile.Read(ref disposed) == 0;
    }

    internal void Enqueue(ApplicationLogEntry entry)
    {
        queue.Writer.TryWrite(entry);
    }

    private static bool IsExcludedCategory(string categoryName)
    {
        foreach (var prefix in ExcludedCategoryPrefixes)
        {
            if (categoryName.StartsWith(prefix, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private async Task ConsumeAsync()
    {
        var reader = queue.Reader;
        try
        {
            while (await reader.WaitToReadAsync(stopping.Token).ConfigureAwait(false))
            {
                while (reader.TryRead(out var entry))
                {
                    try
                    {
                        await writer.WriteAsync(entry, stopping.Token).ConfigureAwait(false);
                        statistics.RecordWritten();
                    }
                    catch (Exception exception) when (exception is not OperationCanceledException || !stopping.IsCancellationRequested)
                    {
                        statistics.RecordFailedWrite();
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Dispose gave up waiting; the entries left in the queue are lost.
        }
    }
}
