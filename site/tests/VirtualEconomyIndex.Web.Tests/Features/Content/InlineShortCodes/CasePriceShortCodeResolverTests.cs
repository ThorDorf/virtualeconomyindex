using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

public sealed class CasePriceShortCodeResolverTests
{
    private static CasePriceShortCodeResolver Create(ContainerPageReadModel? page) =>
        new(new FakeContainerPageQuery(page), PriceFilter, Values, Options());

    [Fact]
    public async Task The_reference_price_carries_source_and_observation_time()
    {
        var html = Render(await Create(ContainerPage(Price(2.5m))).ResolveAsync(Invocation("case-price", "kilowatt-case"), GameContext, default));

        Assert.Equal("<data value=\"2.50\" data-currency-amount=\"2.50\" title=\"Reference price, 19 Dec 2026, 11:55 UTC\">$2.50</data>", html);
    }

    [Fact]
    public async Task An_unknown_slug_a_stale_price_and_a_missing_price_give_the_missing_value()
    {
        Assert.Null(await Create(ContainerPage(Price(2.5m))).ResolveAsync(Invocation("case-price", "unknown"), GameContext, default));
        Assert.Null(await Create(ContainerPage(Price(2.5m, ageMinutes: 500))).ResolveAsync(Invocation("case-price", "kilowatt-case"), GameContext, default));
        Assert.Null(await Create(ContainerPage(null)).ResolveAsync(Invocation("case-price", "kilowatt-case"), GameContext, default));
    }

    [Fact]
    public async Task A_wrong_number_of_arguments_gives_the_missing_value()
    {
        Assert.Null(await Create(ContainerPage(Price(2.5m))).ResolveAsync(Invocation("case-price"), GameContext, default));
        Assert.Null(await Create(ContainerPage(Price(2.5m))).ResolveAsync(Invocation("case-price", "kilowatt-case", "x"), GameContext, default));
    }
}
