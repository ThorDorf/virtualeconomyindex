using System.Globalization;

namespace VirtualEconomyIndex.Worker.Scheduling.Running;

/// <summary>One step of a call, as one line of the <c>/jobs/run</c> answer (architecture section 4.1 step 7).</summary>
/// <param name="JobName">The job.</param>
/// <param name="Status"><see cref="JobRunStatusNames.Succeeded"/> or <see cref="JobRunStatusNames.Failed"/>.</param>
/// <param name="ProcessedCount">Units of work processed.</param>
/// <param name="FailedCount">Units of work that failed.</param>
/// <param name="RemainingCount">The backlog the job reported, when it reported one.</param>
/// <param name="Milliseconds">How long the step took.</param>
/// <param name="IsComplete">True when the step succeeded and completed its run.</param>
public sealed record JobStepReport(
    string JobName,
    string Status,
    int ProcessedCount,
    int FailedCount,
    int? RemainingCount,
    long Milliseconds,
    bool IsComplete)
{
    /// <summary>Written for <see cref="RemainingCount"/> when the job reported no backlog.</summary>
    public const string UnknownRemainingCount = "unknown";

    /// <summary><c>&lt;JobName&gt; &lt;status&gt; processed=&lt;n&gt; failed=&lt;n&gt; remaining=&lt;n&gt; milliseconds=&lt;n&gt;</c>.</summary>
    public string ToLine()
    {
        var remaining = RemainingCount?.ToString(CultureInfo.InvariantCulture) ?? UnknownRemainingCount;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{JobName} {Status} processed={ProcessedCount} failed={FailedCount} remaining={remaining} milliseconds={Milliseconds}");
    }
}
