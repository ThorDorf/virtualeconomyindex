using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;

public sealed class MarketplaceLinkShortCodeResolverTests
{
    private sealed class FakeLinkBuilder(OutboundMarketplaceLink link) : IOutboundMarketplaceLinkBuilder
    {
        public List<(string Slug, string? Item, string? Variant, AffiliatePlacement Placement)> Calls { get; } = [];

        public OutboundMarketplaceLink Build(string marketplaceSlug, string? itemSlug, string? variantSlug, AffiliatePlacement placement)
        {
            Calls.Add((marketplaceSlug, itemSlug, variantSlug, placement));
            return link;
        }
    }

    private static MarketplaceLinkShortCodeResolver Create(FakeLinkBuilder builder, MarketplacePageReadModel? page) =>
        new(new FakeMarketplacePageQuery(page), builder, Values);

    [Fact]
    public async Task The_name_is_the_anchor_and_the_label_follows_in_brackets()
    {
        var builder = new FakeLinkBuilder(new OutboundMarketplaceLink("/go/market/", true, "sponsored nofollow", "affiliate link"));

        var html = Render(await Create(builder, MarketplacePage("market", "Mark<et>")).ResolveAsync(Invocation("marketplace-link", "market"), GameContext, default));

        Assert.Equal("<a href=\"/go/market/\" rel=\"sponsored nofollow\">Mark&lt;et&gt;</a> (affiliate link)", html);
        Assert.Equal(("market", null, null, AffiliatePlacement.ItemSummary), builder.Calls.Single());
    }

    [Fact]
    public async Task A_link_without_a_label_has_no_brackets()
    {
        var builder = new FakeLinkBuilder(new OutboundMarketplaceLink("https://example.test/", false, "noopener", null));

        var html = Render(await Create(builder, MarketplacePage("market", "Market")).ResolveAsync(Invocation("marketplace-link", "market"), GameContext, default));

        Assert.Equal("<a href=\"https://example.test/\" rel=\"noopener\">Market</a>", html);
    }

    [Fact]
    public async Task An_unknown_marketplace_and_bad_arguments_give_the_missing_value()
    {
        var builder = new FakeLinkBuilder(new OutboundMarketplaceLink("/x/", false, "noopener", null));

        Assert.Null(await Create(builder, MarketplacePage("market", "Market")).ResolveAsync(Invocation("marketplace-link", "unknown"), GameContext, default));
        Assert.Null(await Create(builder, MarketplacePage("market", "Market")).ResolveAsync(Invocation("marketplace-link"), GameContext, default));
        Assert.Empty(builder.Calls);
    }
}
