using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Composition.Commands;
using VirtualEconomyIndex.Worker.Scheduling.Hosting;
using VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Hosting;

/// <summary>The four exit codes of <c>--run-job &lt;Name&gt;</c>.</summary>
public sealed class RunJobHostCommandTests
{
    private static async Task<(int ExitCode, string Output)> RunAsync(JobRunnerHarness harness, params string[] arguments)
    {
        await using var scope = harness.Services.CreateAsyncScope();
        var command = Assert.IsType<RunJobHostCommand>(
            scope.ServiceProvider.GetServices<IHostCommand>().Single(candidate => candidate.Name == RunJobHostCommand.CommandName));
        using var output = new StringWriter();
        command.Output = output;
        command.ErrorOutput = output;

        var exitCode = await command.ExecuteAsync(arguments, CancellationToken.None);
        return (exitCode, output.ToString());
    }

    [Fact]
    public async Task A_completed_run_exits_0_even_when_the_job_is_switched_off()
    {
        await using var harness = new JobRunnerHarness(
            [ScriptedJob.Completing("AlphaJob")],
            new Dictionary<string, string?> { ["Jobs:AlphaJob:Enabled"] = "false", ["Jobs:Enabled"] = "false" });

        var (exitCode, output) = await RunAsync(harness, "AlphaJob");

        Assert.Equal(RunJobHostCommand.CompletedExitCode, exitCode);
        Assert.StartsWith("AlphaJob Succeeded", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_failed_step_exits_1()
    {
        await using var harness = new JobRunnerHarness([ScriptedJob.Failing("BrokenJob")]);

        var (exitCode, output) = await RunAsync(harness, "BrokenJob");

        Assert.Equal(RunJobHostCommand.FailedExitCode, exitCode);
        Assert.StartsWith("BrokenJob Failed", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_held_lock_exits_2()
    {
        await using var harness = new JobRunnerHarness([ScriptedJob.Completing("AlphaJob")]);
        harness.Lock.IsHeldElsewhere = true;

        var (exitCode, output) = await RunAsync(harness, "AlphaJob");

        Assert.Equal(RunJobHostCommand.LockHeldExitCode, exitCode);
        Assert.Equal("another call is running\n", output);
    }

    [Theory]
    [InlineData("NoSuchJob")]
    [InlineData(null)]
    public async Task An_unknown_or_missing_name_exits_3_and_lists_the_known_names(string? jobName)
    {
        await using var harness = new JobRunnerHarness([ScriptedJob.Completing("BravoJob"), ScriptedJob.Completing("AlphaJob")]);

        var (exitCode, output) = await RunAsync(harness, jobName is null ? [] : [jobName]);

        Assert.Equal(RunJobHostCommand.UnknownJobExitCode, exitCode);
        Assert.Contains("Known jobs: AlphaJob, BravoJob.", output, StringComparison.Ordinal);
        Assert.Equal(0, harness.Lock.AcquiredCount);
    }
}
