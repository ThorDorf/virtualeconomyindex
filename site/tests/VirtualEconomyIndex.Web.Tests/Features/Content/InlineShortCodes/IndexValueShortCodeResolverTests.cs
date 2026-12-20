using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

public sealed class IndexValueShortCodeResolverTests
{
    private static IndexValueShortCodeResolver Create(IndexPageReadModel? page) => new(new FakeIndexPageQuery(page), Values);

    [Fact]
    public async Task The_last_close_has_two_decimals()
    {
        var html = Render(await Create(IndexPage()).ResolveAsync(Invocation("index-value", "cs2-100"), GameContext, default));

        Assert.Equal(Formatter.FormatIndexValue(1042.37m), html);
    }

    [Fact]
    public async Task An_unknown_slug_and_a_missing_close_give_the_missing_value()
    {
        Assert.Null(await Create(IndexPage()).ResolveAsync(Invocation("index-value", "unknown"), GameContext, default));
        Assert.Null(await Create(IndexPage(lastClose: null)).ResolveAsync(Invocation("index-value", "cs2-100"), GameContext, default));
    }

    [Fact]
    public async Task A_wrong_number_of_arguments_gives_the_missing_value()
    {
        Assert.Null(await Create(IndexPage()).ResolveAsync(Invocation("index-value"), GameContext, default));
    }
}
