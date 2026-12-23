using VirtualEconomyIndex.Data.Queries.Marketplaces;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.Comparison;

/// <summary>
/// Measures two marketplaces on the same things, one round each, without advice and without a total. A number that is not known
/// for both gives no round. Affiliate status is not an input (decision MON-5).
/// </summary>
public static class ComparisonRoundBuilder
{
    /// <summary>What the item of the price round costs on the dearer marketplace.</summary>
    public const decimal PriceBase = 100m;

    /// <param name="comparison">The two marketplaces.</param>
    /// <param name="firstCoverage">Items with a current price on the first marketplace, or null when not known.</param>
    /// <param name="secondCoverage">The same for the second marketplace.</param>
    public static IReadOnlyList<ComparisonRound> Build(MarketplaceVersusReadModel comparison, int? firstCoverage, int? secondCoverage)
    {
        ArgumentNullException.ThrowIfNull(comparison);

        var rounds = new List<ComparisonRound>();

        // The stored figure is (second - first) / first.
        if (comparison.MedianPriceDifferencePercent is { } difference)
        {
            var second = PriceBase + difference;
            Add(ComparisonRoundKind.Price, difference > 0m ? PriceBase / second * PriceBase : PriceBase, difference > 0m ? PriceBase : second, lowerIsBetter: true);
        }

        var firstFees = comparison.First.Fees;
        var secondFees = comparison.Second.Fees;
        if (firstFees.IsConfirmed && secondFees.IsConfirmed)
        {
            Add(ComparisonRoundKind.SellerFee, firstFees.Schedule.SellerFeePercent, secondFees.Schedule.SellerFeePercent, lowerIsBetter: true);
            Add(ComparisonRoundKind.BuyerFee, firstFees.Schedule.BuyerFeePercent, secondFees.Schedule.BuyerFeePercent, lowerIsBetter: true);
            Add(ComparisonRoundKind.DepositFee, firstFees.Schedule.DepositFeePercent, secondFees.Schedule.DepositFeePercent, lowerIsBetter: true);
            Add(ComparisonRoundKind.WithdrawalFee, firstFees.Schedule.WithdrawalFeePercent, secondFees.Schedule.WithdrawalFeePercent, lowerIsBetter: true);
        }

        Add(ComparisonRoundKind.Coverage, firstCoverage, secondCoverage, lowerIsBetter: false);
        return rounds;

        void Add(ComparisonRoundKind kind, decimal? first, decimal? second, bool lowerIsBetter)
        {
            if (first is not { } firstValue || second is not { } secondValue)
            {
                return;
            }

            var better = firstValue == secondValue ? ComparisonSide.None
                : firstValue < secondValue == lowerIsBetter ? ComparisonSide.First
                : ComparisonSide.Second;
            rounds.Add(new ComparisonRound(kind, firstValue, secondValue, better));
        }
    }
}
