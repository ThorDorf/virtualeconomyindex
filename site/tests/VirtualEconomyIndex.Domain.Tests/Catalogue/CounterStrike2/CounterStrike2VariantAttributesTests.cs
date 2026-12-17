using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Domain.Tests.Catalogue;

public sealed class CounterStrike2VariantAttributesTests
{
    [Theory]
    [InlineData(Exterior.FieldTested, true, false, "StatTrak Field-Tested")]
    [InlineData(Exterior.FieldTested, false, false, "Field-Tested")]
    [InlineData(Exterior.FactoryNew, false, true, "Souvenir Factory New")]
    [InlineData(null, false, false, "Standard")]
    public void GetVariantLabelCombinesQualityAndExterior(Exterior? exterior, bool isStatTrak, bool isSouvenir, string expected)
    {
        Assert.Equal(expected, new CounterStrike2VariantAttributes(exterior, isStatTrak, isSouvenir).GetVariantLabel());
    }

    [Fact]
    public void GetDimensionsReturnsQualityAndExterior()
    {
        var dimensions = new CounterStrike2VariantAttributes(Exterior.WellWorn, true, false).GetDimensions();

        Assert.Equal(
            [
                new VariantDimensionValue("quality", "stattrak", "StatTrak", 1),
                new VariantDimensionValue("exterior", "WellWorn", "Well-Worn", 3),
            ],
            dimensions);
    }

    [Fact]
    public void GetDimensionsWithoutExteriorHasOnlyQuality()
    {
        var dimensions = new CounterStrike2VariantAttributes(null, false, false).GetDimensions();

        Assert.Equal([new VariantDimensionValue("quality", "normal", "Normal", 0)], dimensions);
    }

    [Fact]
    public void GetDimensionsMarksSouvenir()
    {
        var dimensions = new CounterStrike2VariantAttributes(Exterior.FactoryNew, false, true).GetDimensions();

        Assert.Equal(new VariantDimensionValue("quality", "souvenir", "Souvenir", 2), dimensions[0]);
    }
}
