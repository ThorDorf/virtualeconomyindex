using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Domain.Tests.Indexes;

public sealed class IndexValueCalculatorTests
{
    private const decimal Divisor = 0.001m;

    private static readonly IndexValueRule Rule = IndexValueRule.Default;

    [Fact]
    public void DefaultRuleIsTheSpecificationRule()
    {
        Assert.Equal(new IndexValueRule(90m, 2, 7), IndexValueRule.Default);
    }

    [Fact]
    public void ValueAtTheRebalancePricesIsOneThousand()
    {
        IndexValueResult result = IndexValueCalculator.Calculate(Constituents(100m, 50m, 10m), Divisor, Rule);

        Assert.Equal(1000.00m, result.Value);
        Assert.Equal(100.00m, result.CoveragePercent);
        Assert.Equal((short)3, result.ConstituentCount);
        Assert.Empty(result.ConstituentsToRemove);
    }

    [Fact]
    public void ValueFollowsTheWeightedPriceRelatives()
    {
        IndexValueResult result = IndexValueCalculator.Calculate(Constituents(110m, 50m, 9m), Divisor, Rule);

        decimal chainLinked = 1000m * ((0.40m * 1.10m) + (0.375m * 1.00m) + (0.225m * 0.90m));
        Assert.Equal(1017.50m, chainLinked);
        Assert.Equal(chainLinked, result.Value);
        Assert.Equal(100.00m, result.CoveragePercent);
    }

    [Fact]
    public void ValueIsNullWhenCoverageIsBelowTheMinimum()
    {
        IndexValueResult result = IndexValueCalculator.Calculate(Constituents(110m, 50m, 9m, thirdIsFresh: false), Divisor, Rule);

        Assert.Equal(77.50m, result.CoveragePercent);
        Assert.Null(result.Value);
        Assert.Empty(result.ConstituentsToRemove);
    }

    [Fact]
    public void ValueUsesTheLastKnownPriceWhenCoverageMeetsALowerMinimum()
    {
        IndexValueResult result = IndexValueCalculator.Calculate(Constituents(110m, 50m, 9m, thirdIsFresh: false), Divisor, Rule with { MinimumCoveragePercent = 70m });

        Assert.Equal(77.50m, result.CoveragePercent);
        Assert.Equal(1017.50m, result.Value);
    }

    [Fact]
    public void CoverageExactlyAtTheMinimumPublishesTheValue()
    {
        IndexValueResult result = IndexValueCalculator.Calculate(Constituents(110m, 50m, 9m, thirdIsFresh: false), Divisor, Rule with { MinimumCoveragePercent = 77.50m });

        Assert.Equal(1017.50m, result.Value);
    }

    [Fact]
    public void ConstituentNotFreshForMoreThanTheCarryForwardDaysIsListedForRemoval()
    {
        IndexValueResult result = IndexValueCalculator.Calculate(Constituents(110m, 50m, 9m, thirdIsFresh: false, thirdDaysSinceLastPrice: 8), Divisor, Rule);

        Assert.Equal([3], result.ConstituentsToRemove);
    }

    [Fact]
    public void ConstituentNotFreshForExactlyTheCarryForwardDaysIsKept()
    {
        IndexValueResult result = IndexValueCalculator.Calculate(Constituents(110m, 50m, 9m, thirdIsFresh: false, thirdDaysSinceLastPrice: 7), Divisor, Rule);

        Assert.Empty(result.ConstituentsToRemove);
    }

    [Fact]
    public void ValueIsNullWhenAConstituentHasNoPriceAtAll()
    {
        ConstituentPrice[] constituents =
        [
            new(1, 0.004m, 0.40m, 110m, true, 0),
            new(2, 0.0075m, 0.375m, 50m, true, 0),
            new(3, 0.0225m, 0.225m, null, false, 0),
        ];

        IndexValueResult result = IndexValueCalculator.Calculate(constituents, Divisor, Rule with { MinimumCoveragePercent = 0m });

        Assert.Null(result.Value);
        Assert.Equal(77.50m, result.CoveragePercent);
    }

    [Fact]
    public void ValueRoundsHalfAwayFromZero()
    {
        ConstituentPrice[] constituents = [new(1, 1m, 1m, 1042.365m, true, 0)];

        IndexValueResult result = IndexValueCalculator.Calculate(constituents, 1m, Rule);

        Assert.Equal(1042.37m, result.Value);
    }

    [Fact]
    public void RemovingAConstituentSpreadsItsWeightProRataAndKeepsTheValueContinuous()
    {
        ConstituentPrice[] before = Constituents(110m, 50m, 9m, thirdIsFresh: false, thirdDaysSinceLastPrice: 8);
        IndexValueResult valueBefore = IndexValueCalculator.Calculate(before, Divisor, Rule with { MinimumCoveragePercent = 70m });
        Assert.Equal([3], valueBefore.ConstituentsToRemove);

        RebalanceResult rebalanced = IndexValueCalculator.RemoveConstituents(before, valueBefore.ConstituentsToRemove, Divisor);

        Assert.Equal([1, 2], rebalanced.Constituents.Select(constituent => constituent.VariantIdentifier));
        Assert.Equal(0.5398773006m, rebalanced.Constituents[0].Weight);
        Assert.Equal(0.4601226994m, rebalanced.Constituents[1].Weight);
        Assert.Equal(1m, rebalanced.Constituents.Sum(constituent => constituent.Weight));
        Assert.Equal([(short)1, (short)2], rebalanced.Constituents.Select(constituent => constituent.Position));

        ConstituentPrice[] after =
        [
            new(1, rebalanced.Constituents[0].Units, rebalanced.Constituents[0].Weight, 110m, true, 0),
            new(2, rebalanced.Constituents[1].Units, rebalanced.Constituents[1].Weight, 50m, true, 0),
        ];
        IndexValueResult valueAfter = IndexValueCalculator.Calculate(after, rebalanced.Divisor, Rule);

        Assert.Equal(1017.50m, valueBefore.Value);
        Assert.Equal(1017.50m, valueAfter.Value);
        Assert.Equal(100.00m, valueAfter.CoveragePercent);
        Assert.Equal((short)2, valueAfter.ConstituentCount);
    }

    [Fact]
    public void AfterARemovalTheValueFollowsTheRemainingConstituents()
    {
        ConstituentPrice[] before = Constituents(110m, 50m, 9m, thirdIsFresh: false, thirdDaysSinceLastPrice: 8);
        RebalanceResult rebalanced = IndexValueCalculator.RemoveConstituents(before, [3], Divisor);

        // Both remaining prices rise 10 percent: the index rises 10 percent from 1,017.50.
        ConstituentPrice[] later =
        [
            new(1, rebalanced.Constituents[0].Units, rebalanced.Constituents[0].Weight, 121m, true, 0),
            new(2, rebalanced.Constituents[1].Units, rebalanced.Constituents[1].Weight, 55m, true, 0),
        ];
        IndexValueResult result = IndexValueCalculator.Calculate(later, rebalanced.Divisor, Rule);

        Assert.Equal(1119.25m, result.Value);
    }

    [Fact]
    public void RemovingAVariantThatIsNotAConstituentThrows()
    {
        Assert.Throws<ArgumentException>(() => IndexValueCalculator.RemoveConstituents(Constituents(100m, 50m, 10m), [99], Divisor));
    }

    [Fact]
    public void RemovingEveryConstituentThrows()
    {
        Assert.Throws<ArgumentException>(() => IndexValueCalculator.RemoveConstituents(Constituents(100m, 50m, 10m), [1, 2, 3], Divisor));
    }

    [Fact]
    public void DailySummaryIsTheFirstTheHighestAndTheLowestValue()
    {
        (decimal open, decimal high, decimal low) = IndexValueCalculator.DailySummary([1000.00m, 1010.50m, 995.25m]);

        Assert.Equal(1000.00m, open);
        Assert.Equal(1010.50m, high);
        Assert.Equal(995.25m, low);
    }

    [Fact]
    public void DailySummaryOfNoValuesThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => IndexValueCalculator.DailySummary([]));
    }

    [Fact]
    public void ArgumentsOutsideTheirRangeThrow()
    {
        ConstituentPrice[] valid = Constituents(100m, 50m, 10m);

        Assert.Throws<ArgumentOutOfRangeException>(() => IndexValueCalculator.Calculate([], Divisor, Rule));
        Assert.Throws<ArgumentOutOfRangeException>(() => IndexValueCalculator.Calculate(valid, 0m, Rule));
        Assert.Throws<ArgumentOutOfRangeException>(() => IndexValueCalculator.Calculate(valid, Divisor, Rule with { MinimumCoveragePercent = 101m }));
        Assert.Throws<ArgumentOutOfRangeException>(() => IndexValueCalculator.Calculate(valid, Divisor, Rule with { DecimalPlaces = -1 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => IndexValueCalculator.Calculate(valid, Divisor, Rule with { MaximumCarryForwardDays = -1 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => IndexValueCalculator.Calculate([new(1, 1m, 1m, 0m, true, 0)], Divisor, Rule));
        Assert.Throws<ArgumentOutOfRangeException>(() => IndexValueCalculator.Calculate([new(1, 1m, 1.5m, 10m, true, 0)], Divisor, Rule));
        Assert.Throws<ArgumentOutOfRangeException>(() => IndexValueCalculator.Calculate([new(1, -1m, 1m, 10m, true, 0)], Divisor, Rule));
        Assert.Throws<ArgumentOutOfRangeException>(() => IndexValueCalculator.Calculate([new(1, 1m, 1m, 10m, false, -1)], Divisor, Rule));
        Assert.Throws<ArgumentException>(() => IndexValueCalculator.Calculate([new(1, 1m, 1m, null, true, 0)], Divisor, Rule));
        Assert.Throws<ArgumentException>(() => IndexValueCalculator.Calculate([new(1, 1m, 0.5m, 10m, true, 0), new(1, 1m, 0.5m, 10m, true, 0)], Divisor, Rule));
    }

    /// <summary>The three constituents of the task: units 0.004, 0.0075, 0.0225, weights 0.40, 0.375, 0.225 (divisor 0.001).</summary>
    private static ConstituentPrice[] Constituents(decimal firstPrice, decimal secondPrice, decimal thirdPrice, bool thirdIsFresh = true, int thirdDaysSinceLastPrice = 0) =>
    [
        new(1, 0.004m, 0.40m, firstPrice, true, 0),
        new(2, 0.0075m, 0.375m, secondPrice, true, 0),
        new(3, 0.0225m, 0.225m, thirdPrice, thirdIsFresh, thirdDaysSinceLastPrice),
    ];
}
