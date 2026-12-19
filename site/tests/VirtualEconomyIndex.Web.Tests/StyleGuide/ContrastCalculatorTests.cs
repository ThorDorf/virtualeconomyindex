using VirtualEconomyIndex.Web.Components.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.StyleGuide;

public sealed class ContrastCalculatorTests
{
    [Fact]
    public void Black_on_white_is_twenty_one_to_one()
    {
        Assert.Equal(21.0, ContrastCalculator.Ratio("#000000", "#ffffff")!.Value, precision: 6);
    }

    [Fact]
    public void The_order_of_the_colours_does_not_matter()
    {
        Assert.Equal(ContrastCalculator.Ratio("#e6edf3", "#0d1117"), ContrastCalculator.Ratio("#0d1117", "#e6edf3"));
    }

    [Fact]
    public void The_dark_ink_on_the_dark_canvas_matches_the_design_document()
    {
        Assert.Equal(16.02, Math.Round(ContrastCalculator.Ratio("#e6edf3", "#0d1117")!.Value, 2));
    }

    [Theory]
    [InlineData("rgb(0 0 0)")]
    [InlineData("#fff")]
    [InlineData("#12345g")]
    [InlineData("")]
    public void A_value_that_is_not_six_digit_hexadecimal_has_no_ratio(string value)
    {
        Assert.Null(ContrastCalculator.Ratio(value, "#ffffff"));
        Assert.False(ContrastCalculator.IsHexadecimalColour(value));
    }
}
