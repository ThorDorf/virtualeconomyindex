using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

/// <summary>Hands the runner the same <see cref="ScriptedJob"/> instances in every scope.</summary>
public sealed class ScriptedJobSource(IReadOnlyList<IBackgroundJob> jobs) : IBackgroundJobSource
{
    public IEnumerable<IBackgroundJob> CreateJobs()
    {
        return jobs;
    }
}
