using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

public sealed class LowestAskShortCodeResolverTests
{
    private static LowestAskShortCodeResolver Create(ItemPageReadModel? item) =>
        new(new FakeItemPageQuery(item), PriceFilter, Values, Options());

    [Fact]
    public async Task The_lowest_ask_names_its_marketplace_in_the_text_and_the_title()
    {
        var resolver = Create(ItemPage(Variant(11, "field-tested", Price(31.20m), Price(29.99m, "Skinport"))));

        var html = Render(await resolver.ResolveAsync(Invocation("lowest-ask", "ak-47-redline"), GameContext, default));

        Assert.Equal(
            "<data value=\"29.99\" data-currency-amount=\"29.99\" title=\"Skinport, 19 Dec 2026, 11:55 UTC\">$29.99</data> on Skinport",
            html);
    }

    [Fact]
    public async Task A_named_variant_is_found_on_the_item_page()
    {
        var resolver = Create(ItemPage(Variant(11, "field-tested", null, Price(29.99m, "Skinport")), Variant(12, "minimal-wear", null, Price(50m, "Buff"))));

        var html = Render(await resolver.ResolveAsync(Invocation("lowest-ask", "ak-47-redline/minimal-wear"), GameContext, default));

        Assert.Contains("$50.00</data> on Buff", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_marketplace_name_is_html_encoded()
    {
        var resolver = Create(ItemPage(Variant(11, "field-tested", null, Price(1m, "<b>Evil</b>"))));

        var html = Render(await resolver.ResolveAsync(Invocation("lowest-ask", "ak-47-redline"), GameContext, default));

        Assert.DoesNotContain("<b>", html, StringComparison.Ordinal);
        Assert.Contains("&lt;b&gt;Evil&lt;/b&gt;", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("unknown-item")]
    [InlineData("ak-47-redline/unknown-variant")]
    public async Task An_unknown_slug_gives_the_missing_value(string argument)
    {
        var resolver = Create(ItemPage(Variant(11, "field-tested", null, Price(29.99m, "Skinport"))));

        Assert.Null(await resolver.ResolveAsync(Invocation("lowest-ask", argument), GameContext, default));
    }

    [Fact]
    public async Task A_stale_or_missing_ask_gives_the_missing_value()
    {
        Assert.Null(await Create(ItemPage(Variant(11, "field-tested", null, Price(29.99m, "Skinport", ageMinutes: 500))))
            .ResolveAsync(Invocation("lowest-ask", "ak-47-redline"), GameContext, default));
        Assert.Null(await Create(ItemPage(Variant(11, "field-tested", Price(1m), null)))
            .ResolveAsync(Invocation("lowest-ask", "ak-47-redline"), GameContext, default));
    }

    [Fact]
    public async Task A_wrong_number_of_arguments_gives_the_missing_value()
    {
        var resolver = Create(ItemPage(Variant(11, "field-tested", null, Price(29.99m, "Skinport"))));

        Assert.Null(await resolver.ResolveAsync(Invocation("lowest-ask"), GameContext, default));
        Assert.Null(await resolver.ResolveAsync(Invocation("lowest-ask", "ak-47-redline", "x"), GameContext, default));
    }
}
