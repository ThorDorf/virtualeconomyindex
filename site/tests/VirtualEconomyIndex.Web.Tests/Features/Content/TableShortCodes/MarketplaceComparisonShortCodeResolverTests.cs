using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;
using static VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes.TableShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes;

public sealed class MarketplaceComparisonShortCodeResolverTests
{
    private static async Task<ShortCodeResult?> ResolveAsync(int rowCount, params string[] arguments)
    {
        var resolver = new MarketplaceComparisonShortCodeResolver(
            new FakeItemPageQuery(ItemPage(Variant(7, "field-tested", Price(20m)))), new FakeComparisonQuery(rowCount), new FakeLinkBuilder(), Table());
        var invocation = new ShortCodeInvocation("table", ["marketplace-comparison", .. arguments], IsBlock: true);
        Assert.True(resolver.CanResolve(invocation));
        return await resolver.ResolveAsync(invocation, GameContext, CancellationToken.None);
    }

    [Fact]
    public async Task The_offers_keep_the_order_of_the_read_model_whoever_pays()
    {
        var block = Assert.IsType<BlockShortCodeResult>(await ResolveAsync(3, "ak-47-redline"));

        var model = Assert.IsType<MarketplaceComparisonBlockViewModel>(block.Model);
        Assert.Equal("AK-47 | Redline (field-tested)", model.ItemName);
        Assert.Equal(["Market 0", "Market 1", "Market 2"], model.Offers.Select(offer => offer.Name));
        Assert.Equal([false, false, true], model.Offers.Select(offer => offer.IsAffiliate));
        Assert.Equal("/go/paying/", model.Offers[2].OutboundUrl);
    }

    [Theory]
    [InlineData("no-such-item")]
    [InlineData]
    [InlineData("ak-47-redline", "extra")]
    public async Task An_unknown_item_or_a_wrong_argument_gives_no_block(params string[] arguments) => Assert.Null(await ResolveAsync(3, arguments));

    [Fact]
    public async Task No_offer_gives_no_block() => Assert.Null(await ResolveAsync(0, "ak-47-redline"));

    [Fact]
    public async Task The_offers_are_capped()
    {
        var block = Assert.IsType<BlockShortCodeResult>(await ResolveAsync(ManyRows, "ak-47-redline"));

        Assert.Equal(MaximumRows, Assert.IsType<MarketplaceComparisonBlockViewModel>(block.Model).Offers.Count);
    }

    /// <summary>Rows by rising price; the third marketplace is the one that pays.</summary>
    private sealed class FakeComparisonQuery(int rowCount) : IMarketplaceComparisonQuery
    {
        public Task<MarketplaceComparisonReadModel?> GetAsync(int variantIdentifier, CancellationToken cancellationToken) =>
            Task.FromResult(variantIdentifier != 7
                ? null
                : new MarketplaceComparisonReadModel(variantIdentifier, [.. Enumerable.Range(0, rowCount).Select(number => new MarketplaceComparisonRowReadModel(
                    (short)number, "Market" + number, "Market " + number, number == 2 ? "paying" : "market-" + number, MarketplaceType.PeerToPeer,
                    Price(10m + number), 0m, Price(10m + number), 4, null, null, true, null, default))]));
    }
}
