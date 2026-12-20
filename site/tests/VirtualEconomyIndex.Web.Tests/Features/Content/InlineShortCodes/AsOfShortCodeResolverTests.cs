using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

public sealed class AsOfShortCodeResolverTests
{
    [Fact]
    public async Task Todays_date_comes_from_the_time_provider()
    {
        var resolver = new AsOfShortCodeResolver(Clock, Values);

        Assert.Equal("19 Dec 2026", Render(await resolver.ResolveAsync(Invocation("as-of"), GameContext, default)));
    }

    [Fact]
    public async Task Arguments_give_the_missing_value()
    {
        Assert.Null(await new AsOfShortCodeResolver(Clock, Values).ResolveAsync(Invocation("as-of", "x"), GameContext, default));
    }
}
