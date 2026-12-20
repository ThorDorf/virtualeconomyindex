using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

public sealed class FeeCheckedShortCodeResolverTests
{
    private static FeeCheckedShortCodeResolver Create(MarketplacePageReadModel? page) => new(new FakeMarketplacePageQuery(page), Values);

    [Fact]
    public async Task The_verification_date_is_formatted_as_a_date()
    {
        var page = MarketplacePage("market", "Market", new DateOnly(2026, 12, 1));

        Assert.Equal("1 Dec 2026", Render(await Create(page).ResolveAsync(Invocation("fee-checked", "market"), GameContext, default)));
    }

    [Fact]
    public async Task An_unknown_marketplace_an_unverified_fee_and_bad_arguments_give_the_missing_value()
    {
        Assert.Null(await Create(MarketplacePage("market", "Market", new DateOnly(2026, 12, 1))).ResolveAsync(Invocation("fee-checked", "unknown"), GameContext, default));
        Assert.Null(await Create(MarketplacePage("market", "Market")).ResolveAsync(Invocation("fee-checked", "market"), GameContext, default));
        Assert.Null(await Create(MarketplacePage("market", "Market", new DateOnly(2026, 12, 1))).ResolveAsync(Invocation("fee-checked"), GameContext, default));
    }
}
