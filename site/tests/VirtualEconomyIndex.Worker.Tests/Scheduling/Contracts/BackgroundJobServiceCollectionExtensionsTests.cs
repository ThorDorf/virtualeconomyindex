using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Contracts;

public sealed class BackgroundJobServiceCollectionExtensionsTests
{
    [Fact]
    public void A_job_is_registered_scoped_and_as_a_background_job()
    {
        var services = new ServiceCollection();

        services.AddBackgroundJob<SampleBackgroundJob>();

        Assert.All(services, descriptor => Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime));
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        using var scope = provider.CreateScope();
        var job = Assert.Single(scope.ServiceProvider.GetServices<IBackgroundJob>());
        Assert.Same(scope.ServiceProvider.GetRequiredService<SampleBackgroundJob>(), job);

        using var otherScope = provider.CreateScope();
        Assert.NotSame(job, otherScope.ServiceProvider.GetRequiredService<IBackgroundJob>());
    }

    [Fact]
    public void A_second_registration_of_the_same_job_is_ignored()
    {
        var services = new ServiceCollection();

        services.AddBackgroundJob<SampleBackgroundJob>();
        services.AddBackgroundJob<SampleBackgroundJob>();

        Assert.Equal(2, services.Count);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        Assert.Single(scope.ServiceProvider.GetServices<IBackgroundJob>());
    }

    [Fact]
    public void A_job_source_is_registered_scoped_once()
    {
        var services = new ServiceCollection();

        services.AddBackgroundJobSource<SampleBackgroundJobSource>();
        services.AddBackgroundJobSource<SampleBackgroundJobSource>();

        Assert.Equal(2, services.Count);
        Assert.All(services, descriptor => Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime));
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        using var scope = provider.CreateScope();
        var source = Assert.Single(scope.ServiceProvider.GetServices<IBackgroundJobSource>());
        Assert.Same(scope.ServiceProvider.GetRequiredService<SampleBackgroundJobSource>(), source);
        Assert.Equal(nameof(SampleBackgroundJob), Assert.Single(source.CreateJobs()).Name);
    }

    [Fact]
    public void Jobs_and_sources_do_not_block_each_other()
    {
        var services = new ServiceCollection();

        services.AddBackgroundJob<SampleBackgroundJob>();
        services.AddBackgroundJobSource<SampleBackgroundJobSource>();

        Assert.Equal(4, services.Count);
    }
}
