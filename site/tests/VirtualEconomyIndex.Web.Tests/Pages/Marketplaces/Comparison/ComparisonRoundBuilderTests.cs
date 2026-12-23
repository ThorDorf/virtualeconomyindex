using VirtualEconomyIndex.Data.Fees;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Pages.Marketplaces.Comparison;

namespace VirtualEconomyIndex.Web.Tests.Pages.Marketplaces.Comparison;

/// <summary>The rounds of a comparison (task WEB-038): only what the numbers show, no winner for a tie.</summary>
public sealed class ComparisonRoundBuilderTests
{
    [Fact]
    public void Every_round_marks_the_marketplace_with_the_better_number()
    {
        var rounds = ComparisonRoundBuilder.Build(Comparison(25m, 12m, 5m), 100, 300);

        Assert.Equal(
            [
                new ComparisonRound(ComparisonRoundKind.Price, 80m, 100m, ComparisonSide.First),
                new ComparisonRound(ComparisonRoundKind.SellerFee, 12m, 5m, ComparisonSide.Second),
                new ComparisonRound(ComparisonRoundKind.BuyerFee, 0m, 0m, ComparisonSide.None),
                new ComparisonRound(ComparisonRoundKind.DepositFee, 0m, 0m, ComparisonSide.None),
                new ComparisonRound(ComparisonRoundKind.WithdrawalFee, 0m, 0m, ComparisonSide.None),
                new ComparisonRound(ComparisonRoundKind.Coverage, 100m, 300m, ComparisonSide.Second),
            ],
            rounds.OrderBy(round => round.Kind));
    }

    [Theory]
    [InlineData(-10, 100, 90, ComparisonSide.Second)]
    [InlineData(0, 100, 100, ComparisonSide.None)]
    public void The_dearer_marketplace_costs_100(int difference, int first, int second, ComparisonSide better) =>
        Assert.Equal(new ComparisonRound(ComparisonRoundKind.Price, first, second, better), ComparisonRoundBuilder.Build(Comparison(difference, 5m, 5m), 100, 100)[0]);

    [Fact]
    public void An_unknown_number_gives_no_round()
    {
        Assert.DoesNotContain(ComparisonRoundBuilder.Build(Comparison(null, 5m, null), null, 100), round => round.Kind is ComparisonRoundKind.Price or ComparisonRoundKind.SellerFee or ComparisonRoundKind.Coverage);
        Assert.Empty(ComparisonRoundBuilder.Build(Comparison(null, 5m, 12m, secondConfirmed: false), 100, null));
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
