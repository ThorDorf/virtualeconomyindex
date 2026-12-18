using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition.CacheInvalidation;
using VirtualEconomyIndex.Data.Composition.Jobs;

namespace VirtualEconomyIndex.Data.Tests.Composition.CacheInvalidation;

/// <summary>FND-026 steps 1 and 4: the configuration fragment, the options and the registration.</summary>
public sealed class CacheInvalidationRegistrationTests
{
    [Fact]
    public void TheFragmentHoldsTheDefaults()
    {
        var path = Directory
            .EnumerateFiles(AppContext.BaseDirectory, "Data.CacheInvalidation.json", SearchOption.AllDirectories)
            .FirstOrDefault();
        Assert.NotNull(path);
        var configuration = new ConfigurationBuilder().AddJsonFile(path, optional: false).Build();

        var options = configuration.GetSection(CacheInvalidationOptions.SectionName).Get<CacheInvalidationOptions>();

        Assert.NotNull(options);
        Assert.True(options.Enabled);
        Assert.Equal(2000, options.MaximumEventsPerCall);
    }

    [Fact]
    public void EnabledRegistersTheSingletonListenerAsTheOnlyHandler()
    {
        using var provider = Build(("CacheInvalidation:Enabled", "true"));
        using var scope = provider.CreateScope();

        var handler = Assert.Single(scope.ServiceProvider.GetServices<IJobStepCompletedHandler>());

        Assert.Same(provider.GetRequiredService<CacheInvalidationListener>(), handler);
    }

    [Fact]
    public void ARepeatedRegistrationAddsNoSecondHandler()
    {
        var services = new ServiceCollection();
        var configuration = Configuration(("CacheInvalidation:Enabled", "true"));
        services.AddLogging();
        services.AddCacheInvalidation(configuration);
        services.AddCacheInvalidation(configuration);

        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IJobStepCompletedHandler));
    }

    [Fact]
    public void DisabledRegistersNoHandler()
    {
        using var provider = Build(("CacheInvalidation:Enabled", "false"));
        using var scope = provider.CreateScope();

        Assert.Empty(scope.ServiceProvider.GetServices<IJobStepCompletedHandler>());
        Assert.Null(provider.GetService<CacheInvalidationListener>());
    }

    [Theory]
    [InlineData("0")]
    [InlineData("100001")]
    public void AMaximumEventsPerCallOutOfRangeFailsValidation(string value)
    {
        using var provider = Build(("CacheInvalidation:MaximumEventsPerCall", value));

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<CacheInvalidationOptions>>().Value);
    }

    [Fact]
    public void TheModuleRegistersTheListener()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var environment = new HostingEnvironment { EnvironmentName = Environments.Development };

        new CacheInvalidationModule().Register(services, Configuration(), environment);

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IJobStepCompletedHandler));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(ICacheInvalidationEventReader));
    }

    private static ServiceProvider Build(params (string Key, string Value)[] values)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<ICacheInvalidationEventReader>(new InMemoryCacheInvalidationEventReader());
        services.AddCacheInvalidation(Configuration(values));
        return services.BuildServiceProvider();
    }

    private static IConfiguration Configuration(params (string Key, string Value)[] values)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(value => new KeyValuePair<string, string?>(value.Key, value.Value)))
            .Build();
    }
}
