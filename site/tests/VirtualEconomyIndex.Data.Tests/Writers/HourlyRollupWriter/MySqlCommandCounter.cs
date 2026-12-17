using System.Diagnostics;

namespace VirtualEconomyIndex.Data.Tests.Writers.HourlyRollupWriter;

/// <summary>
/// Counts the SQL commands that <c>MySqlConnector</c> executes inside one measured block, through the library's
/// <c>Execute</c> activities. A writer opens its own connection from the data source, so the Entity Framework Core statement
/// counter of the fixture does not see it; the activities do. Only activities in the trace started by
/// <see cref="Measure"/> are counted, so work in other threads does not disturb the count.
/// </summary>
internal sealed class MySqlCommandCounter : IDisposable
{
    private const string MySqlConnectorSourceName = "MySqlConnector";
    private const string ExecuteActivityName = "Execute";
    private const string QueryTextTagName = "db.query.text";

    private readonly ActivitySource measurementSource = new("VirtualEconomyIndex.Data.Tests.MySqlCommandCounter");
    private readonly ActivityListener listener;
    private readonly object gate = new();
    private readonly List<string> commandTexts = [];
    private ActivityTraceId measuredTrace;

    public MySqlCommandCounter()
    {
        listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == MySqlConnectorSourceName || source == measurementSource,
            Sample = (ref ActivityCreationOptions<ActivityContext> options) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = Record,
        };
        ActivitySource.AddActivityListener(listener);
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

    /// <summary>Runs <paramref name="action"/> and counts only the commands it executes.</summary>
    public async Task<T> Measure<T>(Func<Task<T>> action)
    {
        lock (gate)
        {
            commandTexts.Clear();
        }

        using var measurement = measurementSource.StartActivity("Measure", ActivityKind.Internal, parentContext: default)
            ?? throw new InvalidOperationException("The measuring activity was not created.");
        measuredTrace = measurement.TraceId;
        return await action();
    }

    public void Dispose()
    {
        listener.Dispose();
        measurementSource.Dispose();
    }

    private void Record(Activity activity)
    {
        if (activity.Source.Name != MySqlConnectorSourceName
            || activity.OperationName != ExecuteActivityName
            || activity.TraceId != measuredTrace)
        {
            return;
        }

        lock (gate)
        {
            commandTexts.Add(activity.GetTagItem(QueryTextTagName) as string ?? string.Empty);
        }
    }
}
