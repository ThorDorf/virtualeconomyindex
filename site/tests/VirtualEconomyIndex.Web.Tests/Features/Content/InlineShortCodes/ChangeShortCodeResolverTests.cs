using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

public sealed class ChangeShortCodeResolverTests
{
    private static ChangeShortCodeResolver Create(ItemPageReadModel? item) =>
        new(new FakeItemPageQuery(item), PriceFilter, Values, Options());

    private static ItemPageReadModel Page(int ageMinutes = 5) =>
        ItemPage(Variant(11, "field-tested", Price(10m, ageMinutes: ageMinutes), null, 4.1m, -2.5m, 12m));

    [Theory]
    [InlineData("24h", "+4.1%")]
    [InlineData("7d", "\u22122.5%")]
    [InlineData("30d", "+12.0%")]
    public async Task Each_window_formats_the_matching_change(string window, string expected)
    {
        var html = Render(await Create(Page()).ResolveAsync(Invocation("change", "ak-47-redline", window), GameContext, default));

        Assert.Equal(System.Text.Encodings.Web.HtmlEncoder.Default.Encode(expected), html);
    }

    [Theory]
    [InlineData("1y")]
    [InlineData("90d")]
    [InlineData("")]
    public async Task An_unknown_window_gives_the_missing_value(string window)
    {
        Assert.Null(await Create(Page()).ResolveAsync(Invocation("change", "ak-47-redline", window), GameContext, default));
    }

    [Fact]
    public async Task An_unknown_slug_a_stale_price_and_a_missing_change_give_the_missing_value()
    {
        Assert.Null(await Create(Page()).ResolveAsync(Invocation("change", "unknown", "7d"), GameContext, default));
        Assert.Null(await Create(Page(ageMinutes: 500)).ResolveAsync(Invocation("change", "ak-47-redline", "7d"), GameContext, default));
        Assert.Null(await Create(ItemPage(Variant(11, "field-tested", Price(10m)))).ResolveAsync(Invocation("change", "ak-47-redline", "7d"), GameContext, default));
    }

    [Fact]
    public async Task A_wrong_number_of_arguments_gives_the_missing_value()
    {
        Assert.Null(await Create(Page()).ResolveAsync(Invocation("change", "ak-47-redline"), GameContext, default));
        Assert.Null(await Create(Page()).ResolveAsync(Invocation("change", "ak-47-redline", "7d", "x"), GameContext, default));
    }
}
