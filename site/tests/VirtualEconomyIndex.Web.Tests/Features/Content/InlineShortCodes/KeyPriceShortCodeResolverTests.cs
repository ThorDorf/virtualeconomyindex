using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Worker.Jobs.ContainerValuationJob;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

public sealed class KeyPriceShortCodeResolverTests
{
    private static KeyPriceShortCodeResolver Create(ContainerPageReadModel? page, string? slug = "kilowatt-case") =>
        new(new FakeContainerPageQuery(page), PriceFilter, Values, Formatter, Options(options => options.KeyPriceContainerSlug = slug), Microsoft.Extensions.Options.Options.Create(new ContainerValuationJobOptions { DefaultKeyPrice = 2.75m }));

    private static ContainerPageReadModel Page(PriceReadModel? keyPrice) =>
        ContainerPage(null, new ContainerPageKeyReadModel("Kilowatt Key", "kilowatt-key", keyPrice));

    [Fact]
    public async Task The_key_price_of_the_configured_case_is_shown()
    {
        var html = Render(await Create(Page(Price(2.49m))).ResolveAsync(Invocation("key-price"), GameContext, default));

        Assert.Contains(">$2.49</data>", html, StringComparison.Ordinal);
        Assert.Contains("title=\"Reference price, 19 Dec 2026, 11:55 UTC\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task No_configured_case_an_unknown_case_a_stale_price_and_a_missing_key_give_the_key_price_of_the_valuation()
    {
        KeyPriceShortCodeResolver[] resolvers =
        [
            Create(Page(Price(2.49m)), slug: null),
            Create(Page(Price(2.49m)), slug: "unknown"),
            Create(Page(Price(2.49m, ageMinutes: 500))),
            Create(ContainerPage(null)),
        ];

        foreach (var resolver in resolvers)
        {
            Assert.Equal("$2.75", Render(await resolver.ResolveAsync(Invocation("key-price"), GameContext, default)));
        }
    }

    [Fact]
    public async Task Arguments_give_the_missing_value()
    {
        Assert.Null(await Create(Page(Price(2.49m))).ResolveAsync(Invocation("key-price", "x"), GameContext, default));
    }
}
