using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace VirtualEconomyIndex.Testing;

/// <summary>Counts the commands a context executes, so a test can assert the statement budget of a query.</summary>
public sealed class StatementCountingInterceptor : DbCommandInterceptor
{
    private readonly object gate = new();
    private readonly List<string> commandTexts = [];

    public int Count
    {
        get
        {
            lock (gate)
            {
                return commandTexts.Count;
            }
        }
    }

    public IReadOnlyList<string> CommandTexts
    {
        get
        {
            lock (gate)
            {
                return commandTexts.ToArray();
            }
        }
    }

    public void Reset()
    {
        lock (gate)
        {
            commandTexts.Clear();
        }
    }

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result)
    {
        Record(command);
        return base.ReaderExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Record(command);
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> NonQueryExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result)
    {
        Record(command);
        return base.NonQueryExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Record(command);
        return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override InterceptionResult<object> ScalarExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<object> result)
    {
        Record(command);
        return base.ScalarExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<object> result,
        CancellationToken cancellationToken = default)
    {
        Record(command);
        return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
    }

    private void Record(DbCommand command)
    {
        lock (gate)
        {
            commandTexts.Add(command.CommandText);
        }
    }
}
