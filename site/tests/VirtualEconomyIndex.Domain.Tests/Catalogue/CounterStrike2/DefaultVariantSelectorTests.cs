using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Domain.Tests.Catalogue;

public sealed class DefaultVariantSelectorTests
{
    private static DefaultVariantCandidate Candidate(int identifier, Exterior? exterior, int? liquidity, bool statTrak = false, bool souvenir = false) =>
        new(identifier, new CounterStrike2VariantAttributes(exterior, statTrak, souvenir), liquidity);

    [Fact]
    public void EmptyInputReturnsNull()
    {
        Assert.Null(DefaultVariantSelector.SelectDefault([]));
    }

    [Fact]
    public void HighestLiquidityNormalVariantWins()
    {
        var result = DefaultVariantSelector.SelectDefault(
        [
            Candidate(1, Exterior.FieldTested, 40),
            Candidate(2, Exterior.MinimalWear, 60),
            Candidate(3, Exterior.FactoryNew, 99, statTrak: true),
        ]);

        Assert.Equal(2, result);
    }

    [Fact]
    public void TiesFollowExteriorOrder()
    {
        var order = new[] { Exterior.FieldTested, Exterior.MinimalWear, Exterior.FactoryNew, Exterior.WellWorn, Exterior.BattleScarred };
        var remaining = order.Select((exterior, index) => Candidate(10 + index, exterior, 50)).Reverse().ToList();

        for (var index = 0; index < order.Length; index++)
        {
            Assert.Equal(10 + index, DefaultVariantSelector.SelectDefault(remaining));
            remaining.RemoveAll(candidate => candidate.VariantIdentifier == 10 + index);
        }
    }

    [Fact]
    public void NullLiquidityCountsAsMinusOne()
    {
        var result = DefaultVariantSelector.SelectDefault(
        [
            Candidate(1, Exterior.FieldTested, null),
            Candidate(2, Exterior.BattleScarred, 0),
        ]);

        Assert.Equal(2, result);
    }

    [Fact]
    public void LowestIdentifierBreaksRemainingTies()
    {
        var result = DefaultVariantSelector.SelectDefault(
        [
            Candidate(7, Exterior.FieldTested, 10),
            Candidate(5, Exterior.FieldTested, 10),
        ]);

        Assert.Equal(5, result);
    }

    [Fact]
    public void FallsBackToAllCandidatesWhenNoNormalVariantExists()
    {
        var result = DefaultVariantSelector.SelectDefault(
        [
            Candidate(1, Exterior.FieldTested, 10, souvenir: true),
            Candidate(2, Exterior.MinimalWear, 20, statTrak: true),
        ]);

        Assert.Equal(2, result);
    }
}
