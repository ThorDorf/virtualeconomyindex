using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Domain.Tests.Indexes;

public sealed class IndexWeightingCalculatorTests
{
    [Fact]
    public void CappedProportionalWeightsCapsTheLargestAndSpreadsTheExcess()
    {
        IReadOnlyList<decimal> weights = IndexWeightingCalculator.CappedProportionalWeights([60m, 25m, 15m], 0.40m);

        Assert.Equal([0.40m, 0.375m, 0.225m], weights);
    }

    [Fact]
    public void CappedProportionalWeightsRepeatsUntilNoWeightExceedsTheCap()
    {
        // First round: 0.50 is capped, which lifts 0.38 to 0.456; second round caps that too.
        IReadOnlyList<decimal> weights = IndexWeightingCalculator.CappedProportionalWeights([50m, 38m, 12m], 0.40m);

        Assert.Equal([0.40m, 0.40m, 0.20m], weights);
    }

    [Fact]
    public void CappedProportionalWeightsOfOneHundredEqualBasesAreOnePercentEach()
    {
        decimal[] bases = Enumerable.Repeat(123.45m, 100).ToArray();

        IReadOnlyList<decimal> weights = IndexWeightingCalculator.CappedProportionalWeights(bases, 0.05m);

        Assert.Equal(100, weights.Count);
        Assert.All(weights, weight => Assert.Equal(0.01m, weight));
        Assert.Equal(1m, weights.Sum());
    }

    [Fact]
    public void CappedProportionalWeightsThrowsWhenTheCapCannotReachOne()
    {
        decimal[] bases = Enumerable.Range(1, 10).Select(value => (decimal)value).ToArray();

        Assert.Throws<ArgumentException>(() => IndexWeightingCalculator.CappedProportionalWeights(bases, 0.05m));
    }

    [Fact]
    public void CappedProportionalWeightsAddsTheRoundingRemainderToTheLargestUncappedWeight()
    {
        // 0.7 is capped at 0.5; the rest, 0.5, is shared 2:1 as 0.3333333333... and 0.1666666666...
        IReadOnlyList<decimal> weights = IndexWeightingCalculator.CappedProportionalWeights([7m, 2m, 1m], 0.5m);

        Assert.Equal([0.5m, 0.3333333333m, 0.1666666667m], weights);
        Assert.Equal(1m, weights.Sum());
    }

    [Fact]
    public void CappedProportionalWeightsSumToExactlyOneForUnevenBases()
    {
        decimal[] bases = Enumerable.Range(1, 37).Select(value => (decimal)(value * value) + 0.7m).ToArray();

        IReadOnlyList<decimal> weights = IndexWeightingCalculator.CappedProportionalWeights(bases, 0.05m);

        Assert.Equal(1m, weights.Sum());
        Assert.All(weights, weight => Assert.True(weight <= 0.05m));
        Assert.All(weights, weight => Assert.Equal(weight, Math.Round(weight, 10)));
    }

    [Fact]
    public void CappedProportionalWeightsAtExactlyFullCapacityAreAllTheCap()
    {
        IReadOnlyList<decimal> weights = IndexWeightingCalculator.CappedProportionalWeights([5m, 3m, 2m, 1m], 0.25m);

        Assert.Equal([0.25m, 0.25m, 0.25m, 0.25m], weights);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-0.1")]
    [InlineData("1.01")]
    public void CappedProportionalWeightsRejectsACapOutsideZeroToOne(string maximumWeight)
    {
        decimal cap = decimal.Parse(maximumWeight, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Throws<ArgumentOutOfRangeException>(() => IndexWeightingCalculator.CappedProportionalWeights([1m, 2m], cap));
    }

    [Fact]
    public void CappedProportionalWeightsRejectsANonPositiveBasisAndAnEmptyList()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => IndexWeightingCalculator.CappedProportionalWeights([1m, 0m], 1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => IndexWeightingCalculator.CappedProportionalWeights([], 1m));
    }

    [Fact]
    public void EqualWeightsOfThreeSumToExactlyOne()
    {
        IReadOnlyList<decimal> weights = IndexWeightingCalculator.EqualWeights(3);

        Assert.Equal(1m, weights.Sum());
        Assert.Equal([0.3333333334m, 0.3333333333m, 0.3333333333m], weights);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(120)]
    public void EqualWeightsSumToExactlyOne(int count)
    {
        IReadOnlyList<decimal> weights = IndexWeightingCalculator.EqualWeights(count);

        Assert.Equal(count, weights.Count);
        Assert.Equal(1m, weights.Sum());
    }

    [Fact]
    public void EqualWeightsRejectsZero()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => IndexWeightingCalculator.EqualWeights(0));
    }

    [Fact]
    public void RebalanceKeepsConstituentsThatCostBillionsOfGameCoins()
    {
        WeightingCandidate[] candidates = [new(11, 1m, 8_194_000_000m), new(12, 1m, 5m)];

        RebalanceResult result = IndexWeightingCalculator.Rebalance(candidates, [0.01m, 0.99m], 1000m);

        // Both prices double, so the index does too, to the two decimals it is published with.
        decimal doubled = result.Constituents.Sum(constituent => constituent.Units * 2m * candidates.Single(candidate => candidate.VariantIdentifier == constituent.VariantIdentifier).Price) / result.Divisor;
        Assert.Equal(2000m, Math.Round(doubled, 2));
        decimal expensiveShare = result.Constituents[0].Units * candidates[0].Price / result.Divisor / 1000m;
        Assert.Equal(0.01m, Math.Round(expensiveShare, 6));
    }

    [Fact]
    public void RebalanceSetsUnitsDivisorAndPositions()
    {
        WeightingCandidate[] candidates =
        [
            new(11, 60m, 100m),
            new(12, 25m, 50m),
            new(13, 15m, 10m),
        ];

        RebalanceResult result = IndexWeightingCalculator.Rebalance(candidates, [0.40m, 0.375m, 0.225m], 1000m);

        Assert.Equal(0.001m, result.Divisor);
        Assert.Equal([0.004m, 0.0075m, 0.0225m], result.Constituents.Select(constituent => constituent.Units));
        Assert.Equal([0.40m, 0.375m, 0.225m], result.Constituents.Select(constituent => constituent.Weight));
        Assert.Equal(new short[] { 1, 2, 3 }, result.Constituents.Select(constituent => constituent.Position));
        Assert.Equal([11, 12, 13], result.Constituents.Select(constituent => constituent.VariantIdentifier));
    }

    [Fact]
    public void RebalanceKeepsTheValueContinuousAndFollowsTheChainLinkedFormula()
    {
        WeightingCandidate[] candidates =
        [
            new(11, 60m, 100m),
            new(12, 25m, 50m),
            new(13, 15m, 10m),
        ];
        decimal[] weights = [0.40m, 0.375m, 0.225m];

        RebalanceResult result = IndexWeightingCalculator.Rebalance(candidates, weights, 1042.37m);

        decimal valueAtRebalance = Sum(result, [100m, 50m, 10m]) / result.Divisor;
        Assert.Equal(1042.37m, Math.Round(valueAtRebalance, 10));

        decimal[] laterPrices = [110m, 50m, 9m];
        decimal valueLater = Sum(result, laterPrices) / result.Divisor;
        decimal chainLinked = 1042.37m * ((0.40m * 110m / 100m) + (0.375m * 50m / 50m) + (0.225m * 9m / 10m));
        Assert.Equal(Math.Round(chainLinked, 10), Math.Round(valueLater, 10));
    }

    [Fact]
    public void RebalanceBreaksPositionTiesByVariantIdentifier()
    {
        WeightingCandidate[] candidates =
        [
            new(30, 1m, 2m),
            new(10, 1m, 3m),
            new(20, 1m, 4m),
        ];

        RebalanceResult result = IndexWeightingCalculator.Rebalance(candidates, IndexWeightingCalculator.EqualWeights(3), 1000m);

        // Variant 30 receives the rounding remainder and so the largest weight.
        Assert.Equal(new short[] { 1, 2, 3 }, result.Constituents.Select(constituent => constituent.Position));

        RebalanceResult tied = IndexWeightingCalculator.Rebalance(candidates, [0.25m, 0.5m, 0.25m], 1000m);
        Assert.Equal(new short[] { 3, 1, 2 }, tied.Constituents.Select(constituent => constituent.Position));
    }

    [Fact]
    public void RebalanceRoundsUnitsToTenDecimals()
    {
        RebalanceResult result = IndexWeightingCalculator.Rebalance([new(1, 1m, 3m)], [1m], 1000m);

        Assert.Equal(0.3333333333m, result.Constituents[0].Units);
        Assert.Equal(0.9999999999m / 1000m, result.Divisor);
    }

    [Fact]
    public void RebalanceRejectsInvalidInput()
    {
        WeightingCandidate[] candidates = [new(1, 1m, 10m), new(2, 1m, 20m)];

        Assert.Throws<ArgumentException>(() => IndexWeightingCalculator.Rebalance(candidates, [1m], 1000m));
        Assert.Throws<ArgumentException>(() => IndexWeightingCalculator.Rebalance([new(1, 1m, 10m), new(1, 1m, 20m)], [0.5m, 0.5m], 1000m));
        Assert.Throws<ArgumentOutOfRangeException>(() => IndexWeightingCalculator.Rebalance([], [], 1000m));
        Assert.Throws<ArgumentOutOfRangeException>(() => IndexWeightingCalculator.Rebalance(candidates, [0.5m, 0.5m], 0m));
        Assert.Throws<ArgumentOutOfRangeException>(() => IndexWeightingCalculator.Rebalance([new(1, 1m, 0m), new(2, 1m, 20m)], [0.5m, 0.5m], 1000m));
        Assert.Throws<ArgumentOutOfRangeException>(() => IndexWeightingCalculator.Rebalance(candidates, [-0.5m, 1.5m], 1000m));
    }

    private static decimal Sum(RebalanceResult result, decimal[] prices)
    {
        decimal total = 0m;
        for (int index = 0; index < prices.Length; index++)
        {
            total += result.Constituents[index].Units * prices[index];
        }

        return total;
    }
}
