using System.Data;
using System.Data.Common;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace VirtualEconomyIndex.Data.Context;

/// <summary>
/// Keeps the connection of a context open between its queries, until the context is disposed at the end of the request or
/// job step. Entity Framework Core otherwise returns it to the pool after every query, and Oracle's driver sends a ping and
/// a change of database each time it takes it out again: three round trips to the database server for one query. A page
/// with 20 queries waited for 60 round trips. A connection that waited longer than <paramref name="maximumIdle"/>, as in a
/// job step that downloads between two queries, is opened again before its next command, because the server may have closed it.
/// </summary>
internal sealed class KeepConnectionOpenInterceptor(TimeSpan maximumIdle, TimeProvider timeProvider) : DbCommandInterceptor, IDbConnectionInterceptor
{
    private readonly ConditionalWeakTable<DbConnection, StrongBox<long>> lastUsed = [];

    public InterceptionResult ConnectionClosing(DbConnection connection, ConnectionEventData eventData, InterceptionResult result)
    {
        lastUsed.GetValue(connection, _ => new StrongBox<long>()).Value = timeProvider.GetTimestamp();
        return InterceptionResult.Suppress();
    }

    public ValueTask<InterceptionResult> ConnectionClosingAsync(DbConnection connection, ConnectionEventData eventData, InterceptionResult result) =>
        ValueTask.FromResult(ConnectionClosing(connection, eventData, result));

    public override InterceptionResult<DbCommand> CommandCreating(CommandCorrelatedEventData eventData, InterceptionResult<DbCommand> result)
    {
        ArgumentNullException.ThrowIfNull(eventData);

        // The time is kept only from the end of one query to the start of the next, so a transaction is never cut.
        if (lastUsed.TryGetValue(eventData.Connection, out var waitingSince))
        {
            lastUsed.Remove(eventData.Connection);
            if (eventData.Connection.State == ConnectionState.Open
                && eventData.Context?.Database.CurrentTransaction is null
                && timeProvider.GetElapsedTime(waitingSince.Value) > maximumIdle)
            {
                eventData.Connection.Close();
                eventData.Connection.Open();
            }
        }

        return result;
    }
}
