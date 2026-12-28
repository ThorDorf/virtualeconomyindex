using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Seo.Routing;

namespace VirtualEconomyIndex.Web.Tests.Seo.Routing;

public sealed class GameSlugCacheTests
{
    /// <summary>On 28 December 2026 gold stood as dollars for some minutes, because the first read after a start had failed.</summary>
    [Fact]
    public async Task GoldIsNeverDollarsWhenTheFirstReadFails()
    {
        var query = new FailingAtFirst(failures: 2);
        await using var services = new ServiceCollection().AddSingleton<IGameListQuery>(query).BuildServiceProvider();
        var cache = new GameSlugCache(
            services.GetRequiredService<IServiceScopeFactory>(), TimeProvider.System, Options.Create(new RoutingOptions()), NullLogger<GameSlugCache>.Instance);

        Assert.True(cache.Contains("osrs"));
        Assert.Throws<InvalidOperationException>(() => cache.GetCurrencyCode("osrs"));
        Assert.Equal("OSRSCOINS", cache.GetCurrencyCode("osrs"));
        Assert.Null(cache.GetCurrencyCode("cs2"));
    }

    private sealed class FailingAtFirst(int failures) : IGameListQuery
    {
        private int calls;

        public Task<GameListReadModel> GetAsync(CancellationToken cancellationToken) => ++calls <= failures
            ? throw new InvalidOperationException("The database does not answer.")
            : Task.FromResult(new GameListReadModel(
                [new(1, "osrs", "Old School RuneScape", "OSRS", 1, "OSRSCOINS"), new(2, "cs2", "Counter-Strike 2", "CS2", 1)]));
    }
}
