using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;

namespace VirtualEconomyIndex.Data.Context;

/// <summary>
/// How long the database took for one context, which is one request or one job step; collected by
/// <see cref="DatabaseTimesInterceptor"/>. It belongs to the context, because the query cache runs its reads outside the flow
/// of the request.
/// </summary>
public sealed class DatabaseTimes
{
    private static readonly ConditionalWeakTable<DbContext, DatabaseTimes> TimesOfContexts = [];

    /// <summary>Opening connections.</summary>
    public TimeSpan Connecting { get; internal set; }

    /// <summary>From sending each statement to its first answer.</summary>
    public TimeSpan Answering { get; internal set; }

    /// <summary>Receiving and reading the rows.</summary>
    public TimeSpan Reading { get; internal set; }

    public int Statements { get; internal set; }

    public static DatabaseTimes Of(DbContext context) => TimesOfContexts.GetValue(context, _ => new DatabaseTimes());
}
