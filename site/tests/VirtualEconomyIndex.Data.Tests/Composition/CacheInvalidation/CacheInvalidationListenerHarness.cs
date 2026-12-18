using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Data.Composition.CacheInvalidation;
using VirtualEconomyIndex.Data.Composition.Jobs;

namespace VirtualEconomyIndex.Data.Tests.Composition.CacheInvalidation;

/// <summary>The listener as the module registers it, with the event table, the output cache store and the log faked.</summary>
internal sealed class CacheInvalidationListenerHarness : IAsyncDisposable
{
    private static readonly JobStepCompletion Completion =
        new("TestJob", "Succeeded", new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc));

    private readonly ServiceProvider provider;

    public CacheInvalidationListenerHarness(int maximumEventsPerCall = 2000, bool withOutputCacheStore = true)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CacheInvalidation:Enabled"] = "true",
                ["CacheInvalidation:MaximumEventsPerCall"] = maximumEventsPerCall.ToString(System.Globalization.CultureInfo.InvariantCulture),
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddProvider(Log));
        services.AddSingleton<ICacheInvalidationEventReader>(Reader);
        if (withOutputCacheStore)
        {
            services.AddSingleton<IOutputCacheStore>(OutputCacheStore);
        }

        services.AddCacheInvalidation(configuration);
        provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    public InMemoryCacheInvalidationEventReader Reader { get; } = new();

    public RecordingOutputCacheStore OutputCacheStore { get; } = new();

    public RecordingLoggerProvider Log { get; } = new();

    public CacheInvalidationListener Listener => provider.GetRequiredService<CacheInvalidationListener>();

    public HybridCache HybridCache => provider.GetRequiredService<HybridCache>();

    public Task CallAsync() => Listener.OnStepCompletedAsync(Completion, CancellationToken.None);

    public async ValueTask DisposeAsync()
    {
        await provider.DisposeAsync();
    }
}
