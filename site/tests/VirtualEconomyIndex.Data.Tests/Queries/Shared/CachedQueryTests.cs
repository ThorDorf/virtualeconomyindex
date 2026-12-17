using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;

namespace VirtualEconomyIndex.Data.Queries;

public sealed class CachedQueryTests
{
    private static readonly string[] NoTags = [];

    [Fact]
    public async Task SecondCallWithTheSameKeyDoesNotRunTheFactory()
    {
        using var provider = CreateProvider();
        var cachedQuery = provider.GetRequiredService<ICachedQuery>();
        var calls = 0;

        Task<string?> Factory(CancellationToken token)
        {
            calls++;
            return Task.FromResult<string?>("value");
        }

        var first = await cachedQuery.GetOrCreateAsync("key", QueryCachePolicyNames.Home, NoTags, Factory, CancellationToken.None);
        var second = await cachedQuery.GetOrCreateAsync("key", QueryCachePolicyNames.Home, NoTags, Factory, CancellationToken.None);

        Assert.Equal("value", first);
        Assert.Equal("value", second);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task NullResultIsCachedToo()
    {
        using var provider = CreateProvider();
        var cachedQuery = provider.GetRequiredService<ICachedQuery>();
        var calls = 0;

        Task<string?> Factory(CancellationToken token)
        {
            calls++;
            return Task.FromResult<string?>(null);
        }

        Assert.Null(await cachedQuery.GetOrCreateAsync("missing", QueryCachePolicyNames.Tool, NoTags, Factory, CancellationToken.None));
        Assert.Null(await cachedQuery.GetOrCreateAsync("missing", QueryCachePolicyNames.Tool, NoTags, Factory, CancellationToken.None));
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task RemovingATagMakesTheNextCallRunTheFactory()
    {
        using var provider = CreateProvider();
        var cachedQuery = provider.GetRequiredService<ICachedQuery>();
        var hybridCache = provider.GetRequiredService<HybridCache>();
        var calls = 0;

        Task<string?> Factory(CancellationToken token)
        {
            calls++;
            return Task.FromResult<string?>("value");
        }

        string[] tags = [CacheTags.Item(7), CacheTags.Prices(1)];
        await cachedQuery.GetOrCreateAsync("tagged", QueryCachePolicyNames.ItemPage, tags, Factory, CancellationToken.None);
        await hybridCache.RemoveByTagAsync(CacheTags.Item(7), CancellationToken.None);
        await cachedQuery.GetOrCreateAsync("tagged", QueryCachePolicyNames.ItemPage, tags, Factory, CancellationToken.None);

        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task UnknownPolicyThrowsAndNamesTheKey()
    {
        using var provider = CreateProvider();
        var cachedQuery = provider.GetRequiredService<ICachedQuery>();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => cachedQuery.GetOrCreateAsync<string>(
            "key", "NoSuchPolicy", NoTags, _ => Task.FromResult<string?>("value"), CancellationToken.None));

        Assert.Contains("Caching:Policies:NoSuchPolicy:DurationSeconds", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RegistrationIsSafeToRepeat()
    {
        var configuration = QueryConfigurationFiles.Build();
        var services = new ServiceCollection();

        services.AddQueryInfrastructure(configuration);
        services.AddQueryInfrastructure(configuration);

        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(ICachedQuery));
        using var provider = services.BuildServiceProvider(validateScopes: true);
        Assert.Equal(TimeProvider.System, provider.GetRequiredService<TimeProvider>());
    }

    private static ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection();
        services.AddQueryInfrastructure(QueryConfigurationFiles.Build());
        return services.BuildServiceProvider();
    }
}
