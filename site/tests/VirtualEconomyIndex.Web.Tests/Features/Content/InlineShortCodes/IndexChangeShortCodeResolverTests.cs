using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

public sealed class IndexChangeShortCodeResolverTests
{
    private static IndexChangeShortCodeResolver Create(IndexPageReadModel? page) => new(new FakeIndexPageQuery(page), Values);

    [Theory]
    [InlineData("7d", 1.5)]
    [InlineData("30d", -2.25)]
    [InlineData("1y", 40)]
    public async Task Each_window_formats_the_matching_change(string window, double expected)
    {
        var html = Render(await Create(IndexPage()).ResolveAsync(Invocation("index-change", "cs2-100", window), GameContext, default));

        Assert.Equal(System.Text.Encodings.Web.HtmlEncoder.Default.Encode(Formatter.FormatChangePercent((decimal)expected)), html);
    }

    [Theory]
    [InlineData("24h")]
    [InlineData("90d")]
    public async Task A_window_without_a_value_gives_the_missing_value(string window)
    {
        Assert.Null(await Create(IndexPage()).ResolveAsync(Invocation("index-change", "cs2-100", window), GameContext, default));
    }

    [Fact]
    public async Task An_unknown_slug_a_missing_change_and_bad_arguments_give_the_missing_value()
    {
        Assert.Null(await Create(IndexPage()).ResolveAsync(Invocation("index-change", "unknown", "7d"), GameContext, default));
        Assert.Null(await Create(IndexPage(change7Days: null)).ResolveAsync(Invocation("index-change", "cs2-100", "7d"), GameContext, default));
        Assert.Null(await Create(IndexPage()).ResolveAsync(Invocation("index-change", "cs2-100"), GameContext, default));
    }
}
