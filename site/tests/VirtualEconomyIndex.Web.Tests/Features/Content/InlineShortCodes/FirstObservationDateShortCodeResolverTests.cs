using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

public sealed class FirstObservationDateShortCodeResolverTests
{
    [Fact]
    public async Task The_configured_date_is_formatted_as_a_date()
    {
        var resolver = new FirstObservationDateShortCodeResolver(Options(options => options.FirstObservationDate = new DateOnly(2026, 3, 4)), Values);

        Assert.Equal("4 Mar 2026", Render(await resolver.ResolveAsync(Invocation("first-observation-date"), GameContext, default)));
    }

    [Fact]
    public async Task No_configured_date_and_arguments_give_the_missing_value()
    {
        Assert.Null(await new FirstObservationDateShortCodeResolver(Options(), Values).ResolveAsync(Invocation("first-observation-date"), GameContext, default));
        var resolver = new FirstObservationDateShortCodeResolver(Options(options => options.FirstObservationDate = new DateOnly(2026, 3, 4)), Values);
        Assert.Null(await resolver.ResolveAsync(Invocation("first-observation-date", "x"), GameContext, default));
    }
}
