using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools;

public sealed class ToolWearSliderTests
{
    [Theory]
    [InlineData("0.0699", "0.069")]
    [InlineData("0.07", "0.07")]
    [InlineData("0.4499999", "0.449")]
    public void A_float_never_moves_into_the_next_exterior(string value, string shown) =>
        Assert.Equal(shown, ToolWearSlider.Text(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void The_ends_of_the_range_stay_exact() => Assert.Equal("0.0605", ToolWearSlider.End(0.0605m));
}
