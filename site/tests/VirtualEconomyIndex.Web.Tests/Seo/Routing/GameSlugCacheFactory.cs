using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Seo.Routing;

namespace VirtualEconomyIndex.Web.Tests.Seo.Routing;

internal static class GameSlugCacheFactory
{
    /// <summary>Builds a cache whose scopes resolve <paramref name="query"/>; the lifetime of the cache is the test.</summary>
    public static GameSlugCache Create(FakeGameListQuery query, FakeTimeProvider timeProvider, RoutingOptions? routingOptions = null)
    {
        var services = new ServiceCollection();
        services.AddScoped<IGameListQuery>(_ => query);
        var provider = services.BuildServiceProvider();

        return new GameSlugCache(
            provider.GetRequiredService<IServiceScopeFactory>(),
            timeProvider,
            Options.Create(routingOptions ?? new RoutingOptions()),
            NullLogger<GameSlugCache>.Instance);
    }
}
