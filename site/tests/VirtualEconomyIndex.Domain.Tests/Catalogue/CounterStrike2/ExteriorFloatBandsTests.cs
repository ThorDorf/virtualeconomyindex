using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Domain.Tests.Catalogue;

public sealed class ExteriorFloatBandsTests
{
    [Theory]
    [InlineData("0", Exterior.FactoryNew)]
    [InlineData("0.0699", Exterior.FactoryNew)]
    [InlineData("0.07", Exterior.MinimalWear)]
    [InlineData("0.15", Exterior.FieldTested)]
    [InlineData("0.38", Exterior.WellWorn)]
    [InlineData("0.45", Exterior.BattleScarred)]
    [InlineData("1", Exterior.BattleScarred)]
    public void FromFloatUsesLowerInclusiveUpperExclusiveBands(string floatValue, Exterior expected)
    {
        Assert.Equal(expected, ExteriorFloatBands.FromFloat(decimal.Parse(floatValue, System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("1.01")]
    public void FromFloatThrowsOutsideZeroToOne(string floatValue)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ExteriorFloatBands.FromFloat(decimal.Parse(floatValue, System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void BandsAreContiguousAndCoverZeroToOne()
    {
        var exteriors = Enum.GetValues<Exterior>();
        Assert.Equal(0m, ExteriorFloatBands.GetBand(exteriors[0]).Minimum);
        Assert.Equal(1m, ExteriorFloatBands.GetBand(exteriors[^1]).Maximum);
        for (var index = 1; index < exteriors.Length; index++)
        {
            Assert.Equal(ExteriorFloatBands.GetBand(exteriors[index - 1]).Maximum, ExteriorFloatBands.GetBand(exteriors[index]).Minimum);
        }
    }

    [Fact]
    public void ExteriorsInRangeExcludesBandsOutsideTheRange()
    {
        var exteriors = ExteriorFloatBands.ExteriorsInRange(0.10m, 0.70m);

        Assert.Equal(4, exteriors.Count);
        Assert.DoesNotContain(Exterior.FactoryNew, exteriors);
    }

    [Fact]
    public void ExteriorsInRangeOfFullRangeHasAllFiveInOrder()
    {
        Assert.Equal(Enum.GetValues<Exterior>(), ExteriorFloatBands.ExteriorsInRange(0m, 1m));
    }

    [Theory]
    [InlineData(Exterior.FactoryNew, "Factory New")]
    [InlineData(Exterior.MinimalWear, "Minimal Wear")]
    [InlineData(Exterior.FieldTested, "Field-Tested")]
    [InlineData(Exterior.WellWorn, "Well-Worn")]
    [InlineData(Exterior.BattleScarred, "Battle-Scarred")]
    public void GetLabelReturnsDisplayName(Exterior exterior, string expected)
    {
        Assert.Equal(expected, ExteriorFloatBands.GetLabel(exterior));
    }
}
