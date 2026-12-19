using VirtualEconomyIndex.Domain.Calculators.Shared;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools;

public sealed class ToolInputReaderTests
{
    [Theory]
    [InlineData("12.34", 1, true, 1234)]
    [InlineData("$12,34", 1, true, 1234)]
    [InlineData("0.03", 3, true, 3)]
    [InlineData("0.02", 3, false, 0)]
    [InlineData("1000000.00", 1, true, 100_000_000)]
    [InlineData("1000000.01", 1, false, 0)]
    [InlineData("", 1, false, 0)]
    [InlineData(null, 1, false, 0)]
    [InlineData("abc", 1, false, 0)]
    [InlineData("1.234", 1, false, 0)]
    public void Money_is_read_within_its_range(string? text, long minimumCents, bool expectedResult, long expectedCents)
    {
        var result = ToolInputReader.TryReadMoney(text, minimumCents, out var cents);

        Assert.Equal(expectedResult, result);
        Assert.Equal(expectedCents, cents);
        Assert.Equal(100_000_000, MoneyAmountParser.MaximumCents);
    }

    [Theory]
    [InlineData("5", true, 5)]
    [InlineData(" 7 ", true, 7)]
    [InlineData("", true, 3)]
    [InlineData(null, true, 3)]
    [InlineData("   ", true, 3)]
    [InlineData("1", true, 1)]
    [InlineData("1000", true, 1000)]
    [InlineData("0", false, 0)]
    [InlineData("1001", false, 0)]
    [InlineData("-5", false, 0)]
    [InlineData("1.5", false, 0)]
    [InlineData("12a", false, 0)]
    [InlineData("99999999999999", false, 0)]
    public void Integer_is_read_within_its_range_and_empty_gives_the_default(string? text, bool expectedResult, int expectedValue)
    {
        var result = ToolInputReader.TryReadInteger(text, 1, 1000, 3, out var value);

        Assert.Equal(expectedResult, result);
        Assert.Equal(expectedValue, value);
    }

    [Theory]
    [InlineData("0", true, "0")]
    [InlineData("1", true, "1")]
    [InlineData("0.25", true, "0.25")]
    [InlineData("0,25", true, "0.25")]
    [InlineData(".5", true, "0.5")]
    [InlineData("0.123456", true, "0.123456")]
    [InlineData("0.1234567", false, "0")]
    [InlineData("1.000001", false, "0")]
    [InlineData("1.5", false, "0")]
    [InlineData("-0.1", false, "0")]
    [InlineData("0.1.2", false, "0")]
    [InlineData(".", false, "0")]
    [InlineData("", false, "0")]
    [InlineData(null, false, "0")]
    [InlineData("abc", false, "0")]
    public void Float_is_read_from_zero_to_one_with_a_dot_or_comma(string? text, bool expectedResult, string expectedValue)
    {
        var result = ToolInputReader.TryReadFloat(text, out var value);

        Assert.Equal(expectedResult, result);
        Assert.Equal(decimal.Parse(expectedValue, System.Globalization.CultureInfo.InvariantCulture), value);
    }

    [Theory]
    [InlineData("ak-47-redline", true)]
    [InlineData("a1", true)]
    [InlineData("AK-47", false)]
    [InlineData("ak 47", false)]
    [InlineData("ak_47", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Slug_accepts_lower_case_letters_digits_and_hyphens(string? text, bool expectedResult)
    {
        var result = ToolInputReader.TryReadSlug(text, out var slug);

        Assert.Equal(expectedResult, result);
        Assert.Equal(expectedResult ? text : string.Empty, slug);
    }

    [Fact]
    public void Slug_of_120_characters_is_accepted_and_121_is_rejected()
    {
        Assert.True(ToolInputReader.TryReadSlug(new string('a', 120), out _));
        Assert.False(ToolInputReader.TryReadSlug(new string('a', 121), out _));
    }
}
