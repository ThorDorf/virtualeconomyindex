using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Domain.Tests.Catalogue;

public sealed class VariantLabelsTests
{
    [Theory]
    [InlineData("Standard", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    [InlineData("Field-Tested", "Field-Tested")]
    public void Only_a_label_that_tells_variants_apart_is_shown(string? label, string? expected) =>
        Assert.Equal(expected, VariantLabels.Shown(label));
}
