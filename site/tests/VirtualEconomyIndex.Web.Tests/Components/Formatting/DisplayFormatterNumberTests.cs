using System.Globalization;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Tests.Components.Formatting;

public sealed class DisplayFormatterNumberTests
{
    private readonly DisplayFormatter formatter = DisplayFormatterFactory.Create();

    [Theory]
    [InlineData(0, CountContext.Table, "0")]
    [InlineData(1_234, CountContext.Table, "1,234")]
    [InlineData(12_400, CountContext.Table, "12,400")]
    [InlineData(999_999, CountContext.Table, "999,999")]
    [InlineData(1_000_000, CountContext.Table, "1.0M")]
    [InlineData(1_240_000, CountContext.Table, "1.2M")]
    [InlineData(2_500_000_000, CountContext.Table, "2.5B")]
    [InlineData(9_999, CountContext.Tile, "9,999")]
    [InlineData(10_000, CountContext.Tile, "10.0K")]
    [InlineData(12_400, CountContext.Tile, "12.4K")]
    [InlineData(999_949, CountContext.Tile, "999.9K")]
    [InlineData(999_999, CountContext.Tile, "1.0M")]
    [InlineData(1_000_000, CountContext.Tile, "1.0M")]
    [InlineData(-1_234, CountContext.Table, "−1,234")]
    public void Counts_are_full_or_compact_by_context(long count, CountContext context, string expected)
    {
        Assert.Equal(expected, formatter.FormatCount(count, context));
    }

    [Fact]
    public void An_unknown_count_context_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => formatter.FormatCount(1, (CountContext)99));
    }

    [Theory]
    [InlineData("31.20", "USD", "$31.20")]
    [InlineData("999999", "USD", "$999,999")]
    [InlineData("999999.99", "USD", "$1.0M")]
    [InlineData("1000000", "USD", "$1.0M")]
    [InlineData("1240000", "USD", "$1.2M")]
    [InlineData("999949999", "USD", "$999.9M")]
    [InlineData("999950000", "USD", "$1.00B")]
    [InlineData("1000000000", "USD", "$1.00B")]
    [InlineData("4210000000", "USD", "$4.21B")]
    [InlineData("4215000000", "USD", "$4.22B")]
    [InlineData("4210000000", "EUR", "€4.21B")]
    [InlineData("4210000000", "PLN", "4.21B zł")]
    [InlineData("4210000000", "CHF", "4.21B CHF")]
    [InlineData("-4210000000", "USD", "−$4.21B")]
    public void Market_values_use_compact_units(string amount, string currencyCode, string expected)
    {
        Assert.Equal(expected, formatter.FormatMarketValue(decimal.Parse(amount, CultureInfo.InvariantCulture), currencyCode));
    }

    [Theory]
    [InlineData("1042.37", "1,042.37")]
    [InlineData("1042.365", "1,042.37")]
    [InlineData("100", "100.00")]
    [InlineData("0", "0.00")]
    [InlineData("1234567.8", "1,234,567.80")]
    [InlineData("-3.5", "−3.50")]
    public void Index_values_have_two_decimals_and_separators(string value, string expected)
    {
        Assert.Equal(expected, formatter.FormatIndexValue(decimal.Parse(value, CultureInfo.InvariantCulture)));
    }

    [Theory]
    [InlineData("0.15", "0.15")]
    [InlineData("0.070312", "0.070312")]
    [InlineData("0.1500000", "0.15")]
    [InlineData("0.07031249", "0.070312")]
    [InlineData("0.0703125", "0.070313")]
    [InlineData("0.5", "0.50")]
    [InlineData("0", "0.00")]
    [InlineData("1", "1.00")]
    [InlineData("0.1234567", "0.123457")]
    [InlineData("0.1000004", "0.10")]
    public void Float_values_have_up_to_six_decimals_and_at_least_two(string value, string expected)
    {
        Assert.Equal(expected, formatter.FormatFloatValue(decimal.Parse(value, CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void No_method_returns_an_empty_string_or_not_available()
    {
        var results = new[]
        {
            formatter.FormatPrice(null),
            formatter.FormatPrice(0m),
            formatter.FormatCompactPrice(0m),
            formatter.FormatPriceRange(0m, 0m),
            formatter.FormatSignedAmount(0m),
            formatter.FormatChangePercent(null),
            formatter.FormatChangePercent(0m),
            formatter.FormatSharePercent(0m),
            formatter.FormatCount(0, CountContext.Table),
            formatter.FormatCount(0, CountContext.Tile),
            formatter.FormatMarketValue(0m),
            formatter.FormatIndexValue(0m),
            formatter.FormatFloatValue(0m),
            formatter.FormatInvariantAmount(0m),
        };

        Assert.All(results, result =>
        {
            Assert.NotEmpty(result);
            Assert.NotEqual("N/A", result, StringComparer.OrdinalIgnoreCase);
        });
    }
}
