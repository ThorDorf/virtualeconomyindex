using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

public sealed class FeeShortCodeResolverTests
{
    private static FeeShortCodeResolver Create(MarketplacePageReadModel? page) => new(new FakeMarketplacePageQuery(page), Values);

    [Theory]
    [InlineData("buyer", 2.5)]
    [InlineData("seller", 15)]
    [InlineData("deposit", 1)]
    [InlineData("withdrawal", 3)]
    public async Task Each_kind_shows_the_configured_fee(string kind, double expected)
    {
        var html = Render(await Create(MarketplacePage("market", "Market")).ResolveAsync(Invocation("fee", "market", kind), GameContext, default));

        Assert.Equal(Formatter.FormatSharePercent((decimal)expected), html);
    }

    [Theory]
    [InlineData("unknown", "seller")]
    [InlineData("market", "other")]
    [InlineData("market", "")]
    public async Task An_unknown_marketplace_or_kind_gives_the_missing_value(string slug, string kind)
    {
        Assert.Null(await Create(MarketplacePage("market", "Market")).ResolveAsync(Invocation("fee", slug, kind), GameContext, default));
    }

    [Fact]
    public async Task A_wrong_number_of_arguments_gives_the_missing_value()
    {
        Assert.Null(await Create(MarketplacePage("market", "Market")).ResolveAsync(Invocation("fee", "market"), GameContext, default));
        Assert.Null(await Create(MarketplacePage("market", "Market")).ResolveAsync(Invocation("fee", "market", "seller", "x"), GameContext, default));
    }
}
