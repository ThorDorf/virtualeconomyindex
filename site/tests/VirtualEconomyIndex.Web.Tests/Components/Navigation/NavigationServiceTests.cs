using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Tests.Components.Navigation;

public sealed class NavigationServiceTests
{
    private static NavigationEntry Entry(NavigationArea area, string path, int order) =>
        new(area, "Key", typeof(NavigationServiceTests), path, order, null);

    private sealed class FakeProvider(params NavigationEntry[] entries) : INavigationEntryProvider
    {
        public int CallCount { get; private set; }

        public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
        {
            CallCount++;
            return ValueTask.FromResult<IReadOnlyList<NavigationEntry>>(entries);
        }
    }

    private static ServiceProvider Build(FakeTimeProvider clock, params INavigationEntryProvider[] providers)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(clock);
        services.AddLogging();
        services.AddNavigation(new ConfigurationBuilder().Build());
        services.AddSingleton<IMemoryCache>(_ => new MemoryCache(new MemoryCacheOptions { Clock = new MemoryCacheClock(clock) }));
        foreach (var provider in providers)
        {
            services.AddScoped(_ => provider);
        }

        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task With_no_provider_every_area_is_empty()
    {
        await using var services = Build(new FakeTimeProvider());
        var service = services.GetRequiredService<INavigationService>();

        foreach (var area in Enum.GetValues<NavigationArea>())
        {
            Assert.Empty(await service.GetEntriesAsync(area, CancellationToken.None));
        }
    }

    [Fact]
    public async Task Entries_of_two_providers_are_merged_and_sorted_by_order_then_path()
    {
        var first = new FakeProvider(Entry(NavigationArea.Header, "/b/", 20), Entry(NavigationArea.Header, "/z/", 10));
        var second = new FakeProvider(Entry(NavigationArea.Header, "/a/", 20), Entry(NavigationArea.Header, "/B/", 20));
        await using var services = Build(new FakeTimeProvider(), first, second);

        var entries = await services.GetRequiredService<INavigationService>().GetEntriesAsync(NavigationArea.Header, CancellationToken.None);

        Assert.Equal(["/z/", "/B/", "/a/", "/b/"], entries.Select(entry => entry.Path));
    }

    [Fact]
    public async Task Only_entries_of_the_requested_area_are_returned()
    {
        var provider = new FakeProvider(Entry(NavigationArea.Header, "/h/", 1), Entry(NavigationArea.Footer, "/f/", 1));
        await using var services = Build(new FakeTimeProvider(), provider);
        var service = services.GetRequiredService<INavigationService>();

        Assert.Equal(["/f/"], (await service.GetEntriesAsync(NavigationArea.Footer, CancellationToken.None)).Select(entry => entry.Path));
        Assert.Empty(await service.GetEntriesAsync(NavigationArea.AccountMenu, CancellationToken.None));
    }

    [Fact]
    public async Task Providers_are_called_once_inside_600_seconds_and_again_after()
    {
        var clock = new FakeTimeProvider();
        var provider = new FakeProvider(Entry(NavigationArea.Header, "/a/", 1));
        await using var services = Build(clock, provider);
        var service = services.GetRequiredService<INavigationService>();

        await service.GetEntriesAsync(NavigationArea.Header, CancellationToken.None);
        clock.Advance(TimeSpan.FromSeconds(599));
        await service.GetEntriesAsync(NavigationArea.Footer, CancellationToken.None);
        Assert.Equal(1, provider.CallCount);

        clock.Advance(TimeSpan.FromSeconds(2));
        await service.GetEntriesAsync(NavigationArea.Header, CancellationToken.None);
        Assert.Equal(2, provider.CallCount);
    }

    [Fact]
    public async Task A_list_built_while_link_targets_could_not_be_looked_up_is_rebuilt_after_the_short_pause()
    {
        var clock = new FakeTimeProvider();
        var provider = new FakeProvider(Entry(NavigationArea.Header, "/a/", 1));
        await using var services = Build(clock, provider);
        services.GetRequiredService<IMemoryCache>().Set(NavigationTargetAvailability.PausedCacheKey, true, TimeSpan.FromSeconds(10));
        var service = services.GetRequiredService<INavigationService>();

        await service.GetEntriesAsync(NavigationArea.Header, CancellationToken.None);
        await service.GetEntriesAsync(NavigationArea.Header, CancellationToken.None);
        Assert.Equal(1, provider.CallCount);

        clock.Advance(TimeSpan.FromSeconds(11));
        await service.GetEntriesAsync(NavigationArea.Header, CancellationToken.None);
        clock.Advance(TimeSpan.FromSeconds(11));
        await service.GetEntriesAsync(NavigationArea.Header, CancellationToken.None);
        Assert.Equal(2, provider.CallCount);
    }
}
