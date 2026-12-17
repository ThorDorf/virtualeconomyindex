using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Worker.Scheduling;
using VirtualEconomyIndex.Worker.Scheduling.Hosting;
using VirtualEconomyIndex.Worker.Scheduling.Running;
using VirtualEconomyIndex.Worker.Tests.Scheduling.Contracts;
using VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Hosting;

public sealed class JobRegistryTests
{
    private static JobRegistry CreateRegistry(Action<IServiceCollection> configure)
    {
        var services = new ServiceCollection();
        configure(services);
        var provider = services.BuildServiceProvider();
        return new JobRegistry(provider.GetRequiredService<IServiceScopeFactory>());
    }

    [Fact]
    public void Registered_jobs_and_the_jobs_of_every_source_are_listed_in_ordinal_order()
    {
        var registry = CreateRegistry(services =>
        {
            services.AddBackgroundJob<SampleBackgroundJob>();
            services.AddSingleton<IBackgroundJobSource>(new ScriptedJobSource([ScriptedJob.Completing("ConnectorPollingJob:Skinport"), ScriptedJob.Completing("AlphaJob")]));
        });

        Assert.Equal(["AlphaJob", "ConnectorPollingJob:Skinport", nameof(SampleBackgroundJob)], registry.JobNames);
        Assert.True(registry.Contains("AlphaJob"));
        Assert.False(registry.Contains("alphajob"));
    }

    [Fact]
    public void Two_jobs_with_the_same_name_throw()
    {
        var registry = CreateRegistry(services =>
            services.AddSingleton<IBackgroundJobSource>(new ScriptedJobSource([ScriptedJob.Completing("AlphaJob"), ScriptedJob.Completing("AlphaJob")])));

        var exception = Assert.Throws<InvalidOperationException>(() => registry.JobNames);

        Assert.Contains("'AlphaJob'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void The_reserved_name_JobRunEndpoint_throws()
    {
        var registry = CreateRegistry(services =>
            services.AddSingleton<IBackgroundJobSource>(new ScriptedJobSource([ScriptedJob.Completing(JobStateRecord.JobRunEndpointName)])));

        Assert.Throws<InvalidOperationException>(() => registry.JobNames);
    }
}
