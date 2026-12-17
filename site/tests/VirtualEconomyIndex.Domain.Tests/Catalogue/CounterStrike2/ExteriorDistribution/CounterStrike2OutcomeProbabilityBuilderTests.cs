using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Domain.Tests.Catalogue;

public sealed class CounterStrike2OutcomeProbabilityBuilderTests
{
    [Fact]
    public void Build_WithStatTrak_ReturnsEightRowsWithSplitProbabilities()
    {
        var rows = CounterStrike2OutcomeProbabilityBuilder.Build(0.10m, 0.70m, 0.10m, ExteriorDropBands.Default);

        Assert.Equal(8, rows.Count);
        Assert.Equal(0.0775m, rows.Single(row => row.Exterior == Exterior.FieldTested && row.IsStatTrak).Probability);
        Assert.Equal(0.6974m, rows.Single(row => row.Exterior == Exterior.FieldTested && !row.IsStatTrak).Probability);
    }

    [Fact]
    public void Build_WithoutStatTrak_ReturnsOnlyNormalRows()
    {
        var rows = CounterStrike2OutcomeProbabilityBuilder.Build(0.10m, 0.70m, 0m, ExteriorDropBands.Default);

        Assert.Equal(4, rows.Count);
        Assert.All(rows, row => Assert.False(row.IsStatTrak));
    }

    [Fact]
    public void Build_Always_SumsToOne()
    {
        var rows = CounterStrike2OutcomeProbabilityBuilder.Build(0.00m, 1.00m, 0.10m, ExteriorDropBands.Default);

        Assert.InRange(Math.Abs(rows.Sum(row => row.Probability) - 1m), 0m, 0.0000001m);
    }

    [Fact]
    public void Build_WithInvalidStatTrakProbability_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CounterStrike2OutcomeProbabilityBuilder.Build(0m, 1m, 1.5m, ExteriorDropBands.Default));
    }
}
