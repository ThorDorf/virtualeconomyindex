using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Tests.Seo.DescriptiveText.Engine;

public sealed class SummaryNumberFormatsTests
{
    [Fact]
    public void MoneyUsesDollarsAndTwoDecimals()
    {
        Assert.Equal("$1,234.56", SummaryNumberFormats.Money(1234.56m));
        Assert.Equal("$0.50", SummaryNumberFormats.Money(0.5m));
    }

    [Fact]
    public void PercentIsAbsoluteWithOneDecimal()
    {
        Assert.Equal("12.5", SummaryNumberFormats.Percent(-12.46m));
        Assert.Equal("3.0", SummaryNumberFormats.Percent(3m));
    }

    [Fact]
    public void CountHasThousandsSeparators()
    {
        Assert.Equal("12,345", SummaryNumberFormats.Count(12345));
    }

    [Theory]
    [InlineData(1, "1st")]
    [InlineData(2, "2nd")]
    [InlineData(3, "3rd")]
    [InlineData(4, "4th")]
    [InlineData(11, "11th")]
    [InlineData(12, "12th")]
    [InlineData(13, "13th")]
    [InlineData(21, "21st")]
    [InlineData(22, "22nd")]
    [InlineData(101, "101st")]
    [InlineData(111, "111th")]
    public void OrdinalUsesEnglishSuffixes(int value, string expected)
    {
        Assert.Equal(expected, SummaryNumberFormats.Ordinal(value));
    }

    [Fact]
    public void MultipleHasOneDecimal()
    {
        Assert.Equal("2.5", SummaryNumberFormats.Multiple(2.46m));
    }
}
