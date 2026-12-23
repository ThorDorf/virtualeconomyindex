using System.Data.Common;
using System.Globalization;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace VirtualEconomyIndex.Data.Context;

/// <summary>
/// Lets MySQL itself end a query of a context after <paramref name="maximumSeconds"/>. The command timeout of Oracle's driver and
/// the cancellation of a page or job step only stop the waiting: the query went on in the server for minutes and slowed
/// every other one. The limit is a hint in the statement, so it costs no extra round trip. MySQL knows such a limit only for
/// reading, and the hint has its place only in a statement that starts with <c>SELECT</c>; others stay as they are.
/// </summary>
internal sealed class QueryTimeLimitInterceptor(int maximumSeconds) : DbCommandInterceptor
{
    private const string Select = "SELECT ";
    private const string HintStart = "/*+ ";

    private readonly string limit = string.Create(CultureInfo.InvariantCulture, $"MAX_EXECUTION_TIME({maximumSeconds * 1000L}) ");

    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        ArgumentNullException.ThrowIfNull(command);
#pragma warning disable CA2100 // Only a fixed hint with a number is added.
        command.CommandText = AddLimit(command.CommandText);
#pragma warning restore CA2100
        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default) => ValueTask.FromResult(ReaderExecuting(command, eventData, result));

    /// <summary>A statement has one place for hints, so the limit joins the hints that are there.</summary>
    internal string AddLimit(string statement)
    {
        if (!statement.StartsWith(Select, StringComparison.Ordinal))
        {
            return statement;
        }

        var rest = statement[Select.Length..];
        return rest.StartsWith(HintStart, StringComparison.Ordinal)
            ? Select + HintStart + limit + rest[HintStart.Length..]
            : Select + HintStart + limit + "*/ " + rest;
    }
}
