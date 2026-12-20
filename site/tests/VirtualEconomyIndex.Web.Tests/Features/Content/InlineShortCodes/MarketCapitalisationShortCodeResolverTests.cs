using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

public sealed class MarketCapitalisationShortCodeResolverTests
{
    private static GameHubReadModel Hub() =>
        new(new GameHubGameReadModel(1, "cs2", "Counter-Strike 2"), [], [], [], [], [], [], []);

    private static MarketCapitalisationReadModel Snapshots(int ageMinutes = 30, params decimal[] values) =>
        new(CapitalisationScopeType.Game, 1, [.. values.Select(value => new MarketCapitalisationPointReadModel(Now.UtcDateTime.AddMinutes(-ageMinutes), false, value, null, 10, 10))]);

    private static (MarketCapitalisationShortCodeResolver Resolver, FakeMarketCapitalisationQuery Query) Create(GameHubReadModel? hub, MarketCapitalisationReadModel? snapshots)
    {
        var query = new FakeMarketCapitalisationQuery(snapshots);
        return (new MarketCapitalisationShortCodeResolver(new FakeGameHubQuery(hub), query, PriceFilter, Values, Clock, Options()), query);
    }

    [Fact]
    public async Task The_newest_listed_value_is_shown_with_source_and_time_for_the_game_scope()
    {
        var (resolver, query) = Create(Hub(), Snapshots(30, 4_000_000_000m, 4_210_000_000m));

        var html = Render(await resolver.ResolveAsync(Invocation("market-capitalisation", "cs2"), GameContext, default));

        Assert.Contains(">" + Formatter.FormatMarketValue(4_210_000_000m) + "</data>", html, StringComparison.Ordinal);
        Assert.Contains("title=\"Listed market capitalisation, 19 Dec 2026, 11:30 UTC\"", html, StringComparison.Ordinal);
        Assert.Equal((CapitalisationScopeType.Game, 1), query.Requested);
    }

    [Fact]
    public async Task An_unknown_game_no_snapshot_and_a_stale_snapshot_give_the_missing_value()
    {
        Assert.Null(await Create(null, Snapshots(30, 1m)).Resolver.ResolveAsync(Invocation("market-capitalisation", "cs2"), GameContext, default));
        Assert.Null(await Create(Hub(), null).Resolver.ResolveAsync(Invocation("market-capitalisation", "cs2"), GameContext, default));
        Assert.Null(await Create(Hub(), Snapshots(30)).Resolver.ResolveAsync(Invocation("market-capitalisation", "cs2"), GameContext, default));
        Assert.Null(await Create(Hub(), Snapshots(500, 1m)).Resolver.ResolveAsync(Invocation("market-capitalisation", "cs2"), GameContext, default));
    }

    [Fact]
    public async Task A_wrong_number_of_arguments_gives_the_missing_value()
    {
        Assert.Null(await Create(Hub(), Snapshots(30, 1m)).Resolver.ResolveAsync(Invocation("market-capitalisation"), GameContext, default));
    }
}
