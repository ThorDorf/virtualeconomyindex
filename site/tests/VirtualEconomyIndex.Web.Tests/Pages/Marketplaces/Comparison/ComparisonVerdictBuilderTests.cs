using VirtualEconomyIndex.Data.Fees;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Pages.Marketplaces.Comparison;

namespace VirtualEconomyIndex.Web.Tests.Pages.Marketplaces.Comparison;

/// <summary>The sentences of the verdict (task WEB-038): only what the numbers show, nothing for a tie.</summary>
public sealed class ComparisonVerdictBuilderTests
{
    [Fact]
    public void Each_finding_names_the_marketplace_with_the_better_number()
    {
        var verdicts = ComparisonVerdictBuilder.Build(Comparison(25m, 12m, 5m), 100, 300);

        Assert.Equal(
            [
                new ComparisonVerdict(ComparisonVerdictKind.LowerPrice, "Alpha", "Beta", 20m),
                new ComparisonVerdict(ComparisonVerdictKind.LowerSellerFee, "Beta", "Alpha", 5m, 12m),
                new ComparisonVerdict(ComparisonVerdictKind.LargerCoverage, "Beta", "Alpha", 300m, 100m),
            ],
            verdicts);
    }

    [Fact]
    public void A_lower_price_on_the_second_marketplace_is_stated_as_it_is_stored() =>
        Assert.Equal(
            new ComparisonVerdict(ComparisonVerdictKind.LowerPrice, "Beta", "Alpha", 10m),
            Assert.Single(ComparisonVerdictBuilder.Build(Comparison(-10m, 5m, 5m), 100, 100)));

    [Fact]
    public void A_tie_gives_no_finding() =>
        Assert.Empty(ComparisonVerdictBuilder.Build(Comparison(0m, 5m, 5m), 100, 100));

    [Fact]
    public void An_unknown_number_gives_no_finding()
    {
        Assert.Empty(ComparisonVerdictBuilder.Build(Comparison(null, 5m, null), null, 100));
        Assert.Empty(ComparisonVerdictBuilder.Build(Comparison(null, 5m, 12m, secondConfirmed: false), 100, null));
    }

    private static MarketplaceVersusReadModel Comparison(decimal? medianDifference, decimal? firstFee, decimal? secondFee, bool secondConfirmed = true) => new(
        Marketplace(1, "Alpha", firstFee, true),
        Marketplace(2, "Beta", secondFee, secondConfirmed),
        true,
        100,
        medianDifference,
        medianDifference,
        50,
        50,
        []);

    private static MarketplaceVersusMarketplaceReadModel Marketplace(short identifier, string name, decimal? sellerFee, bool confirmed) => new(
        identifier,
        name,
        name.ToLowerInvariant(),
        MarketplaceType.PeerToPeer,
        new MarketplaceFeeSettings(name, new MarketplaceFeeSchedule(MarketplaceFeeModel.Percentage, 0m, sellerFee, 0m, 0m), MarketplaceFeeNotes.None, null, null, confirmed));
}
