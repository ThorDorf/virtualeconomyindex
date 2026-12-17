using System.Globalization;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Tests.Components.Formatting;

public sealed class DisplayFormatterPercentTests
{
    private readonly DisplayFormatter formatter = DisplayFormatterFactory.Create();

    [Theory]
    [InlineData("4.1", "+4.1%")]
    [InlineData("-12.3", "−12.3%")]
    [InlineData("0", "0.0%")]
    [InlineData("0.04", "0.0%")]
    [InlineData("-0.04", "0.0%")]
    [InlineData("0.05", "+0.1%")]
    [InlineData("-0.05", "−0.1%")]
    [InlineData("99.94", "+99.9%")]
    [InlineData("99.95", "+100%")]
    [InlineData("-99.95", "−100%")]
    [InlineData("100", "+100%")]
    [InlineData("100.4", "+100%")]
    [InlineData("250.5", "+251%")]
    [InlineData("-250.5", "−251%")]
    [InlineData("999", "+999%")]
    [InlineData("999.4", "+999%")]
    [InlineData("999.5", ">+999%")]
    [InlineData("1000", ">+999%")]
    [InlineData("123456", ">+999%")]
    [InlineData("-999", "−999%")]
    [InlineData("-999.5", "<−999%")]
    public void Change_percentages_have_a_sign_and_the_right_precision(string value, string expected)
    {
        Assert.Equal(expected, formatter.FormatChangePercent(decimal.Parse(value, CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void A_missing_change_is_an_em_dash()
    {
        Assert.Equal("—", formatter.FormatChangePercent(null));
    }

    [Theory]
    [InlineData("0.26", "0.26%")]
    [InlineData("0", "0.00%")]
    [InlineData("0.994", "0.99%")]
    [InlineData("0.995", "1.0%")]
    [InlineData("1", "1.0%")]
    [InlineData("12.34", "12.3%")]
    [InlineData("12.35", "12.4%")]
    [InlineData("100", "100.0%")]
    [InlineData("62.5", "62.5%")]
    public void Share_percentages_have_no_sign(string value, string expected)
    {
        Assert.Equal(expected, formatter.FormatSharePercent(decimal.Parse(value, CultureInfo.InvariantCulture)));
    }
}
