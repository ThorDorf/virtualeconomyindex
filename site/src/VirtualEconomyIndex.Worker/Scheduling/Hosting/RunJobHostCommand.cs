using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Composition.Commands;
using VirtualEconomyIndex.Worker.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Scheduling.Hosting;

/// <summary>
/// <c>--run-job &lt;Name&gt;</c> (architecture sections 4.1 and 9.1): runs steps of one job until its run completes or a step
/// fails, under the <c>jobs:run</c> lock, whatever the schedule and <c>Jobs:Enabled</c> say. Exit codes:
/// <see cref="CompletedExitCode"/>, <see cref="FailedExitCode"/>, <see cref="LockHeldExitCode"/> and
/// <see cref="UnknownJobExitCode"/> (which lists the known names).
/// </summary>
public sealed class RunJobHostCommand(JobRegistry registry, IServiceProvider services) : IHostCommand
{
    public const string CommandName = "run-job";

    public const int CompletedExitCode = 0;

    public const int FailedExitCode = 1;

    public const int LockHeldExitCode = 2;

    public const int UnknownJobExitCode = 3;

    public string Name => CommandName;

    /// <summary>Where the report goes; the console unless a test replaces it.</summary>
    internal TextWriter Output { get; set; } = Console.Out;

    /// <summary>Where errors go; the console unless a test replaces it.</summary>
    internal TextWriter ErrorOutput { get; set; } = Console.Error;

    public async Task<int> ExecuteAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);

        var jobName = arguments.Count > 0 ? arguments[0] : null;
        if (string.IsNullOrWhiteSpace(jobName))
        {
            await ErrorOutput.WriteLineAsync($"--{CommandName} needs a job name. {DescribeKnownJobs()}").ConfigureAwait(false);
            return UnknownJobExitCode;
        }

        if (!registry.Contains(jobName))
        {
            await ErrorOutput.WriteLineAsync($"Unknown job '{jobName}'. {DescribeKnownJobs()}").ConfigureAwait(false);
            return UnknownJobExitCode;
        }

        var runner = services.GetRequiredService<JobRunner>();
        var report = await runner.RunSingleJobAsync(jobName, cancellationToken).ConfigureAwait(false);
        await Output.WriteAsync(report.ToText()).ConfigureAwait(false);
        return report.Outcome switch
        {
            JobRunCallOutcome.LockHeld => LockHeldExitCode,
            JobRunCallOutcome.UnknownJob => UnknownJobExitCode,
            JobRunCallOutcome.TableMissing => FailedExitCode,
            _ => report.HasFailedStep ? FailedExitCode : CompletedExitCode,
        };
    }

    private string DescribeKnownJobs()
    {
        return registry.JobNames.Count == 0
            ? "Known jobs: none."
            : "Known jobs: " + string.Join(", ", registry.JobNames) + ".";
    }
}
