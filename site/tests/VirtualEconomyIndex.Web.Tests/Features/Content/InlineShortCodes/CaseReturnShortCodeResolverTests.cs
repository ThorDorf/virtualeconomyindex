using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

public sealed class CaseReturnShortCodeResolverTests
{
    private static CaseReturnShortCodeResolver Create(ContainerPageReadModel? page) =>
        new(new FakeContainerPageQuery(page), Values, Options());

    [Fact]
    public async Task The_return_ratio_is_shown_as_a_percent()
    {
        var html = Render(await Create(ContainerPage(null, valuation: CaseExpectedValueShortCodeResolverTests.Valuation(0.62m))).ResolveAsync(Invocation("case-return", "kilowatt-case"), GameContext, default));

        Assert.Equal(Formatter.FormatSharePercent(62m), html);
    }

    [Fact]
    public async Task An_unknown_slug_and_a_missing_valuation_give_the_missing_value()
    {
        Assert.Null(await Create(ContainerPage(null, valuation: CaseExpectedValueShortCodeResolverTests.Valuation())).ResolveAsync(Invocation("case-return", "unknown"), GameContext, default));
        Assert.Null(await Create(ContainerPage(null)).ResolveAsync(Invocation("case-return", "kilowatt-case"), GameContext, default));
    }

    [Fact]
    public async Task A_wrong_number_of_arguments_gives_the_missing_value()
    {
        Assert.Null(await Create(ContainerPage(null, valuation: CaseExpectedValueShortCodeResolverTests.Valuation())).ResolveAsync(Invocation("case-return", "kilowatt-case", "x"), GameContext, default));
    }
}
