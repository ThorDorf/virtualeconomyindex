using System.Globalization;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Domain.Tests.Catalogue;

public sealed class ExteriorDistributionCalculatorTests
{
    [Theory]
    [InlineData("0.00", "1.00", new[] { "0.0300", "0.2400", "0.3300", "0.2400", "0.1600" })]
    [InlineData("0.10", "0.70", new[] { "0", "0.0700", "0.7748", "0.0339", "0.1212" })]
    [InlineData("0.00", "0.50", new[] { "0.2400", "0.2452", "0.4450", "0.0407", "0.0291" })]
    public void Calculate_WithDefaultBands_ReturnsExpectedProbabilities(string minimum, string maximum, string[] expected)
    {
        var result = ExteriorDistributionCalculator.Calculate(Parse(minimum), Parse(maximum), ExteriorDropBands.Default);

        var exteriors = Enum.GetValues<Exterior>();
        for (var index = 0; index < exteriors.Length; index++)
        {
            var expectedValue = Parse(expected[index]);
            if (expectedValue == 0m)
            {
                Assert.DoesNotContain(exteriors[index], result.Keys);
            }
            else
            {
                Assert.Equal(expectedValue, result[exteriors[index]]);
            }
        }

        // The published 4-decimal values may sum to 0.9999 or 1.0001; the unrounded values sum to 1.
        Assert.InRange(Math.Abs(result.Values.Sum() - 1m), 0m, 0.0001m);
    }

    [Theory]
    [InlineData("0.00", "1.00")]
    [InlineData("0.10", "0.70")]
    [InlineData("0.00", "0.50")]
    [InlineData("0.06", "0.80")]
    public void Calculate_Always_SumsToOne(string minimum, string maximum)
    {
        var result = ExteriorDistributionCalculator.CalculateExact(Parse(minimum), Parse(maximum), ExteriorDropBands.Default);

        Assert.InRange(Math.Abs(result.Sum(pair => pair.Value) - 1m), 0m, 0.0000001m);
    }

    [Theory]
    [InlineData("-0.1", "0.5")]
    [InlineData("0.5", "1.1")]
    [InlineData("0.5", "0.5")]
    [InlineData("0.6", "0.5")]
    public void Calculate_WithInvalidRange_Throws(string minimum, string maximum)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ExteriorDistributionCalculator.Calculate(Parse(minimum), Parse(maximum), ExteriorDropBands.Default));
    }

    [Fact]
    public void ExteriorDropBands_WhenValuesDoNotSumToOne_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ExteriorDropBands(0.1m, 0.2m, 0.3m, 0.2m, 0.1m));
    }

    [Fact]
    public void ExteriorDropBands_Default_HasSpecifiedValues()
    {
        var bands = ExteriorDropBands.Default;

        Assert.Equal(0.03m, bands.FactoryNew);
        Assert.Equal(0.24m, bands.MinimalWear);
        Assert.Equal(0.33m, bands.FieldTested);
        Assert.Equal(0.24m, bands.WellWorn);
        Assert.Equal(0.16m, bands.BattleScarred);
    }

    private static decimal Parse(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);
}
