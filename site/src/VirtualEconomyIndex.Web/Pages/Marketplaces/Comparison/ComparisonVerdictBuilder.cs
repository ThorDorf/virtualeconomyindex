using VirtualEconomyIndex.Data.Fees;
using VirtualEconomyIndex.Data.Queries.Marketplaces;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.Comparison;

/// <summary>
/// States at most three findings from the data of two marketplaces, each with its number and without advice. A tie and a
/// number that is not known give no finding. Affiliate status is not an input (decision MON-5).
/// </summary>
public static class ComparisonVerdictBuilder
{
    private const decimal Hundred = 100m;

    /// <param name="comparison">The two marketplaces.</param>
    /// <param name="firstCoverage">Items with a current price on the first marketplace, or null when not known.</param>
    /// <param name="secondCoverage">The same for the second marketplace.</param>
    public static IReadOnlyList<ComparisonVerdict> Build(MarketplaceVersusReadModel comparison, int? firstCoverage, int? secondCoverage)
    {
        ArgumentNullException.ThrowIfNull(comparison);

        var first = comparison.First.Name;
        var second = comparison.Second.Name;
        var verdicts = new List<ComparisonVerdict>();

        // The stored figure is (second - first) / first. It is turned into "costs so much less" on the cheaper one.
        if (comparison.MedianPriceDifferencePercent is { } difference and not 0m)
        {
            verdicts.Add(difference > 0m
                ? new(ComparisonVerdictKind.LowerPrice, first, second, difference / (Hundred + difference) * Hundred)
                : new(ComparisonVerdictKind.LowerPrice, second, first, -difference));
        }

        if (SellerFee(comparison.First.Fees) is { } firstFee && SellerFee(comparison.Second.Fees) is { } secondFee && firstFee != secondFee)
        {
            verdicts.Add(firstFee < secondFee
                ? new(ComparisonVerdictKind.LowerSellerFee, first, second, firstFee, secondFee)
                : new(ComparisonVerdictKind.LowerSellerFee, second, first, secondFee, firstFee));
        }

        if (firstCoverage is { } firstCount && secondCoverage is { } secondCount && firstCount != secondCount)
        {
            verdicts.Add(firstCount > secondCount
                ? new(ComparisonVerdictKind.LargerCoverage, first, second, firstCount, secondCount)
                : new(ComparisonVerdictKind.LargerCoverage, second, first, secondCount, firstCount));
        }

        return verdicts;
    }

    private static decimal? SellerFee(MarketplaceFeeSettings fees) => fees.IsConfirmed ? fees.Schedule.SellerFeePercent : null;
}
