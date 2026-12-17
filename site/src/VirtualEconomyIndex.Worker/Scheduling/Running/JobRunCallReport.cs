using System.Globalization;
using System.Text;

namespace VirtualEconomyIndex.Worker.Scheduling.Running;

/// <summary>What one <c>/jobs/run</c> call or one <c>--run-job</c> did (architecture section 4.1 step 7).</summary>
/// <param name="Outcome">How the call ended.</param>
/// <param name="Steps">Every step that ran, in order.</param>
/// <param name="BudgetUsedMilliseconds">Time from the start of the call to its end.</param>
/// <param name="BudgetMilliseconds">The call budget, <c>Jobs:StepBudgetSeconds</c>.</param>
/// <param name="StillDueCount">Jobs that were due but did not run, or that must continue, because the budget was used.</param>
/// <param name="Message">The error of <see cref="JobRunCallOutcome.TableMissing"/> or the name of <see cref="JobRunCallOutcome.UnknownJob"/>.</param>
public sealed record JobRunCallReport(
    JobRunCallOutcome Outcome,
    IReadOnlyList<JobStepReport> Steps,
    long BudgetUsedMilliseconds,
    long BudgetMilliseconds,
    int StillDueCount,
    string? Message)
{
    /// <summary>The whole answer when another call holds the lock.</summary>
    public const string LockHeldText = "another call is running";

    /// <summary>True when at least one step failed.</summary>
    public bool HasFailedStep => Steps.Any(step => step.Status == JobRunStatusNames.Failed);

    public static JobRunCallReport ForLockHeld()
    {
        return new JobRunCallReport(JobRunCallOutcome.LockHeld, [], 0, 0, 0, null);
    }

    public static JobRunCallReport ForUnknownJob(string jobName)
    {
        return new JobRunCallReport(JobRunCallOutcome.UnknownJob, [], 0, 0, 0, jobName);
    }

    /// <summary>
    /// The plain-text answer: one line per step and a last line with the budget used and the jobs still due; the lock
    /// text when another call held the lock; an error line naming the missing table.
    /// </summary>
    public string ToText()
    {
        switch (Outcome)
        {
            case JobRunCallOutcome.LockHeld:
                return LockHeldText + "\n";
            case JobRunCallOutcome.UnknownJob:
                return "unknown job " + Message + "\n";
        }

        var text = new StringBuilder();
        foreach (var step in Steps)
        {
            text.Append(step.ToLine()).Append('\n');
        }

        if (Outcome == JobRunCallOutcome.TableMissing)
        {
            text.Append("error: ").Append(Message).Append('\n');
        }

        text.Append(ToSummaryLine()).Append('\n');
        return text.ToString();
    }

    /// <summary><c>budget milliseconds=&lt;used&gt; of=&lt;budget&gt; still-due=&lt;n&gt;</c>, also the summary of the <c>JobRunEndpoint</c> row.</summary>
    public string ToSummaryLine()
    {
        return string.Create(
            CultureInfo.InvariantCulture,
            $"budget milliseconds={BudgetUsedMilliseconds} of={BudgetMilliseconds} steps={Steps.Count} failed-steps={Steps.Count(step => step.Status == JobRunStatusNames.Failed)} still-due={StillDueCount}");
    }
}
