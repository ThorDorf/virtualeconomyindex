using System.Data.Common;
using System.Globalization;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace VirtualEconomyIndex.Data.Context;

/// <summary>
/// Gives every query of a context two hints for MySQL. They stand in the statement, so they cost no extra round trip.
/// <para>
/// The time limit lets MySQL itself end a query after <paramref name="maximumSeconds"/>. The command timeout of Oracle's driver and
/// the cancellation of a page or job step only stop the waiting: the query went on in the server for minutes and slowed
/// every other one. MySQL knows such a limit only for reading, and a hint has its place only in a statement that starts with
/// <c>SELECT</c>; others stay as they are.
/// </para>
/// <para>
/// The optimizer switch gives the query the choices MySQL has by itself, also where the host of the database switched them off. Without
/// them MySQL no longer works a joined subquery into the query around it but builds it whole first, and Entity Framework writes
/// such a subquery for every left join on more than one table: the marketplaces of one item then read the listings of all
/// items, almost a second per item page.
/// </para>
/// </summary>
internal sealed class QueryHintInterceptor(int maximumSeconds) : DbCommandInterceptor
{
    private const string Select = "SELECT ";
    private const string HintStart = "/*+ ";

    // Named one by one: the word "default" stands for the settings of the server, which are the ones to replace.
    private const string OptimizerSwitch = "derived_merge=on,derived_condition_pushdown=on,semijoin=on,materialization=on";

    private readonly string hints = string.Create(
        CultureInfo.InvariantCulture,
        $"MAX_EXECUTION_TIME({maximumSeconds * 1000L}) SET_VAR(optimizer_switch='{OptimizerSwitch}') ");

    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        ArgumentNullException.ThrowIfNull(command);
#pragma warning disable CA2100 // Only fixed hints with a number are added.
        command.CommandText = AddHints(command.CommandText);
#pragma warning restore CA2100
        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default) => ValueTask.FromResult(ReaderExecuting(command, eventData, result));

    /// <summary>A statement has one place for hints, so these join the hints that are there.</summary>
    internal string AddHints(string statement)
    {
        if (!statement.StartsWith(Select, StringComparison.Ordinal))
        {
            return statement;
        }

        var rest = statement[Select.Length..];
        return rest.StartsWith(HintStart, StringComparison.Ordinal)
            ? Select + HintStart + hints + rest[HintStart.Length..]
            : Select + HintStart + hints + "*/ " + rest;
    }
}
