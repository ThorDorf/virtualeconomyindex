using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

public sealed class CountShortCodeResolverTests
{
    private static CountShortCodeResolver Create(int marketplaces) => new(new FakeMarketplaceListQuery(marketplaces), Values);

    [Fact]
    public async Task Marketplaces_are_counted_from_the_list()
    {
        Assert.Equal(Formatter.FormatCount(12, VirtualEconomyIndex.Web.Components.Formatting.CountContext.Tile), Render(await Create(12).ResolveAsync(Invocation("count", "marketplaces"), GameContext, default)));
    }

    [Theory]
    [InlineData("items")]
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
