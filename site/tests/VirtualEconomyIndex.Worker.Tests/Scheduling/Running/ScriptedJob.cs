using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

/// <summary>A job whose steps run the given delegate and whose contexts are kept for the assertions.</summary>
public sealed class ScriptedJob(string name, Func<JobStepContext, CancellationToken, Task<JobStepResult>> step) : IBackgroundJob
{
    private readonly List<JobStepContext> contexts = [];

    public string Name => name;

    public IReadOnlyList<JobStepContext> Contexts
    {
        get
        {
            lock (contexts)
            {
                return contexts.ToList();
            }
        }
    }

    public static ScriptedJob Completing(string name)
    {
        return new ScriptedJob(name, (_, _) => Task.FromResult(JobStepResult.Completed(1, 0, "done")));
    }

    public static ScriptedJob Failing(string name)
    {
        return new ScriptedJob(name, (_, _) => throw new InvalidOperationException("the step broke"));
    }

    public Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        lock (contexts)
        {
            contexts.Add(context);
        }

        return step(context, cancellationToken);
    }
}
