using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

public sealed class PriceShortCodeResolverTests
{
    private static PriceShortCodeResolver Create(ItemPageReadModel? item, VariantPageReadModel? variant, Action<InlineShortCodeOptions>? configure = null) =>
        new(new FakeItemPageQuery(item), new FakeVariantPageQuery(variant), PriceFilter, Values, new FakeGameSlugCache(), Options(configure));

    [Fact]
    public async Task The_default_variant_price_carries_source_and_observation_time()
    {
        var resolver = Create(ItemPage(Variant(11, "field-tested", Price(31.20m))), null);

        var html = Render(await resolver.ResolveAsync(Invocation("price", "ak-47-redline"), GameContext, default));

        Assert.Equal(
            "<data value=\"31.20\" data-currency-amount=\"31.20\" title=\"Reference price, 19 Dec 2026, 11:55 UTC\">$31.20</data>",
            html);
    }

    [Fact]
    public async Task A_game_with_its_own_exchange_shows_its_own_currency_with_drawn_coins()
    {
        var resolver = Create(ItemPage(Variant(11, "default", Price(1830m))), null);

        var html = Render(await resolver.ResolveAsync(Invocation("price", "ak-47-redline"), new("/learn/example/", "gw2"), default));

        Assert.EndsWith(">18<span class=\"coin coin--silver\">s</span> 30<span class=\"coin coin--copper\">c</span></data>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-currency-amount", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_named_variant_is_read_from_the_variant_page()
    {
        var resolver = Create(null, VariantPage(Price(8.5m, "Skinport")));

        var html = Render(await resolver.ResolveAsync(Invocation("price", "ak-47-redline/field-tested"), GameContext, default));

        Assert.Contains("title=\"Skinport, 19 Dec 2026, 11:55 UTC\">$8.50</data>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_game_of_the_page_is_used_and_the_configured_game_otherwise()
    {
        var query = new FakeItemPageQuery(ItemPage(Variant(11, "field-tested", Price(1m))));
        var resolver = new PriceShortCodeResolver(query, new FakeVariantPageQuery(null), PriceFilter, Values, new FakeGameSlugCache(), Options(options => options.GameSlug = "configured"));

        await resolver.ResolveAsync(Invocation("price", "ak-47-redline"), GameContext, default);
        await resolver.ResolveAsync(Invocation("price", "ak-47-redline"), new VirtualEconomyIndex.Web.Features.Content.ShortCodes.ShortCodeContext("/articles/x/", null), default);

        Assert.Equal(["cs2", "configured"], query.Calls.Select(call => call.Game));
    }

    [Theory]
    [InlineData("unknown-item")]
    [InlineData("ak-47-redline/unknown-variant")]
    [InlineData("a/b/c")]
    [InlineData("/field-tested")]
    public async Task An_unknown_or_malformed_reference_gives_the_missing_value(string argument)
    {
        var resolver = Create(ItemPage(Variant(11, "field-tested", Price(31.20m))), null);

        Assert.Null(await resolver.ResolveAsync(Invocation("price", argument), GameContext, default));
    }

    [Fact]
    public async Task A_stale_price_gives_the_missing_value()
    {
        var resolver = Create(ItemPage(Variant(11, "field-tested", Price(31.20m, ageMinutes: 400))), null);

        Assert.Null(await resolver.ResolveAsync(Invocation("price", "ak-47-redline"), GameContext, default));
    }

    [Fact]
    public async Task An_item_without_a_price_gives_the_missing_value()
    {
        var resolver = Create(ItemPage(Variant(11, "field-tested", null)), null);

        Assert.Null(await resolver.ResolveAsync(Invocation("price", "ak-47-redline"), GameContext, default));
    }

    [Theory]
    [InlineData]
    [InlineData("ak-47-redline", "extra")]
    [InlineData("")]
    public async Task A_wrong_number_of_arguments_gives_the_missing_value(params string[] arguments)
    {
        var resolver = Create(ItemPage(Variant(11, "field-tested", Price(31.20m))), null);

        Assert.Null(await resolver.ResolveAsync(Invocation("price", arguments), GameContext, default));
    }

    [Fact]
    public void It_answers_only_for_its_own_name()
    {
        var resolver = Create(null, null);

        Assert.True(resolver.CanResolve(Invocation("price", "a")));
        Assert.False(resolver.CanResolve(Invocation("lowest-ask", "a")));
    }
}
