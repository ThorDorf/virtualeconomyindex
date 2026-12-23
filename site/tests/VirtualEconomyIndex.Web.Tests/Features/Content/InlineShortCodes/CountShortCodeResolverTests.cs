using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

public sealed class CountShortCodeResolverTests
{
    private static CountShortCodeResolver Create(int marketplaces) => new(
        new FakeGameMarketplacesQuery(marketplaces),
        new FixedGameListQuery(new GameListEntryReadModel(1, "cs2", "Counter-Strike 2", "CS2", 900), new GameListEntryReadModel(2, "eve", "EVE Online", "EVE", 75)),
        Values);

    [Fact]
    public async Task A_marketplace_of_several_games_is_counted_once()
    {
        Assert.Equal(Formatter.FormatCount(12, VirtualEconomyIndex.Web.Components.Formatting.CountContext.Tile), Render(await Create(12).ResolveAsync(Invocation("count", "marketplaces"), GameContext, default)));
    }

    [Fact]
    public async Task Items_are_counted_over_every_open_game()
    {
        Assert.Equal(Formatter.FormatCount(975, VirtualEconomyIndex.Web.Components.Formatting.CountContext.Tile), Render(await Create(12).ResolveAsync(Invocation("count", "items"), GameContext, default)));
    }

    [Fact]
    public async Task Open_games_are_counted()
    {
        Assert.Equal("2", Render(await Create(12).ResolveAsync(Invocation("count", "games"), GameContext, default)));
    }

    [Theory]
    [InlineData("variants")]
    [InlineData("cases")]
    [InlineData("collections")]
    [InlineData("other")]
    public async Task A_count_without_a_source_gives_the_missing_value(string kind)
    {
        Assert.Null(await Create(12).ResolveAsync(Invocation("count", kind), GameContext, default));
    }

    [Fact]
    public async Task An_empty_list_and_bad_arguments_give_the_missing_value()
    {
        Assert.Null(await Create(0).ResolveAsync(Invocation("count", "marketplaces"), GameContext, default));
        Assert.Null(await Create(12).ResolveAsync(Invocation("count"), GameContext, default));
    }
}
