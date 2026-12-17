using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Contracts;

public sealed class SampleBackgroundJobSource : IBackgroundJobSource
{
    public IEnumerable<IBackgroundJob> CreateJobs()
    {
        return [new SampleBackgroundJob()];
    }
}
