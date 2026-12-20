using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

public sealed class CaseExpectedValueShortCodeResolverTests
{
    private static CaseExpectedValueShortCodeResolver Create(ContainerPageReadModel? page) =>
        new(new FakeContainerPageQuery(page), Values, Options());

    internal static ContainerPageValuationReadModel Valuation(decimal ratio = 0.62m) =>
        new(1.55m, 2.5m, ratio, 0.98m, Now.UtcDateTime.AddHours(-3));

    [Fact]
    public async Task The_expected_value_names_its_source_and_calculation_time()
    {
        var html = Render(await Create(ContainerPage(null, valuation: Valuation())).ResolveAsync(Invocation("case-expected-value", "kilowatt-case"), GameContext, default));

        Assert.Equal("<data value=\"1.55\" data-currency-amount=\"1.55\" title=\"Case expected value, 19 Dec 2026, 09:00 UTC\">$1.55</data>", html);
    }

    [Fact]
    public async Task An_unknown_slug_and_a_missing_valuation_give_the_missing_value()
    {
        Assert.Null(await Create(ContainerPage(null, valuation: Valuation())).ResolveAsync(Invocation("case-expected-value", "unknown"), GameContext, default));
        Assert.Null(await Create(ContainerPage(null)).ResolveAsync(Invocation("case-expected-value", "kilowatt-case"), GameContext, default));
    }

    [Fact]
    public async Task A_wrong_number_of_arguments_gives_the_missing_value()
    {
        Assert.Null(await Create(ContainerPage(null, valuation: Valuation())).ResolveAsync(Invocation("case-expected-value"), GameContext, default));
    }
}
