using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace VirtualEconomyIndex.Data.Context;

/// <summary>Adds the duration of every statement to the <see cref="DatabaseTimes"/> of its context.</summary>
internal sealed class DatabaseTimesInterceptor : DbCommandInterceptor, IDbConnectionInterceptor
{
    public override ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command, CommandExecutedEventData eventData, DbDataReader result, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        if (eventData.Context is { } context)
        {
            var times = DatabaseTimes.Of(context);
            times.Answering += eventData.Duration;
            times.Statements++;
        }

        return ValueTask.FromResult(result);
    }

    public override InterceptionResult DataReaderDisposing(DbCommand command, DataReaderDisposingEventData eventData, InterceptionResult result)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        if (eventData.Context is { } context)
        {
            var times = DatabaseTimes.Of(context);
            times.Reading += eventData.Duration;
        }

        return result;
    }

    public Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        if (eventData.Context is { } context)
        {
            var times = DatabaseTimes.Of(context);
            times.Connecting += eventData.Duration;
        }

        return Task.CompletedTask;
    }
}
