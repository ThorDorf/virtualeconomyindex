using System.Globalization;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Tests.Components.Formatting;

public sealed class DisplayFormatterPriceTests
{
    private readonly DisplayFormatter formatter = DisplayFormatterFactory.Create();

    [Theory]
    [InlineData("0.0004312", "USD", "$0.0004312")]
    [InlineData("31.20", "USD", "$31.20")]
    [InlineData("1204.50", "USD", "$1,204.50")]
    [InlineData("18450", "USD", "$18,450")]
    [InlineData("31.20", "EUR", "€31.20")]
    [InlineData("31.20", "GBP", "£31.20")]
    [InlineData("31.20", "PLN", "31.20 zł")]
    [InlineData("31.20", "DKK", "kr 31.20")]
    [InlineData("31.20", "SEK", "kr 31.20")]
    [InlineData("31.20", "NOK", "kr 31.20")]
    [InlineData("31.20", "CHF", "31.20 CHF")]
    [InlineData("31.20", "chf", "31.20 CHF")]
    [InlineData("-4.20", "USD", "−$4.20")]
    [InlineData("-4.20", "PLN", "−4.20 zł")]
    [InlineData("-4.20", "SEK", "−kr 4.20")]
    [InlineData("0", "USD", "$0.00")]
    [InlineData("0.0099", "USD", "$0.0099")]
    [InlineData("0.01", "USD", "$0.01")]
    [InlineData("0.00999999", "USD", "$0.01")]
    [InlineData("0.004", "USD", "$0.004")]
    [InlineData("0.00431249", "USD", "$0.004312")]
    [InlineData("0.00431250", "USD", "$0.004313")]
    [InlineData("-0.0004312", "USD", "−$0.0004312")]
    [InlineData("9999.99", "USD", "$9,999.99")]
    [InlineData("9999.995", "USD", "$10,000")]
    [InlineData("10000", "USD", "$10,000")]
    [InlineData("10000.49", "USD", "$10,000")]
    [InlineData("10000.50", "USD", "$10,001")]
    [InlineData("99999.99", "USD", "$100,000")]
    [InlineData("100000", "USD", "$100,000")]
    [InlineData("1234567.89", "USD", "$1,234,568")]
    [InlineData("0.005", "USD", "$0.005")]
    [InlineData("12.345", "USD", "$12.35")]
    public void Prices_follow_the_magnitude_and_currency_rules(string amount, string currencyCode, string expected)
    {
        Assert.Equal(expected, formatter.FormatPrice(decimal.Parse(amount, CultureInfo.InvariantCulture), currencyCode));
    }

    [Fact]
    public void A_missing_price_is_an_em_dash()
    {
        Assert.Equal("—", formatter.FormatPrice(null));
        Assert.Equal("—", formatter.FormatPrice(null, "EUR"));
    }

    [Fact]
    public void The_default_currency_is_United_States_dollars()
    {
        Assert.Equal("$31.20", formatter.FormatPrice(31.2m));
    }

    [Fact]
    public void A_blank_currency_code_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => formatter.FormatPrice(1m, " "));
    }

    [Theory]
    [InlineData("31.20", "$31.20")]
    [InlineData("99999.99", "$100,000")]
    [InlineData("100000", "$100.0K")]
    [InlineData("100049", "$100.0K")]
    [InlineData("999949", "$999.9K")]
    [InlineData("999950", "$1.0M")]
    [InlineData("1200000", "$1.2M")]
    [InlineData("1250000", "$1.3M")]
    [InlineData("4210000000", "$4.2B")]
    [InlineData("999950000", "$1.0B")]
    [InlineData("-1200000", "−$1.2M")]
    [InlineData("-31.20", "−$31.20")]
    public void Compact_prices_start_at_one_hundred_thousand(string amount, string expected)
    {
        Assert.Equal(expected, formatter.FormatCompactPrice(decimal.Parse(amount, CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void Compact_prices_use_the_currency_placement()
    {
        Assert.Equal("1.2M zł", formatter.FormatCompactPrice(1_200_000m, "PLN"));
        Assert.Equal("kr 1.2M", formatter.FormatCompactPrice(1_200_000m, "SEK"));
        Assert.Equal("€1.2M", formatter.FormatCompactPrice(1_200_000m, "EUR"));
    }

    [Theory]
    [InlineData("28.90", "33.10", "USD", "$28.90–$33.10")]
    [InlineData("28.90", "33.10", "EUR", "€28.90–€33.10")]
    [InlineData("28.90", "33.10", "PLN", "28.90 zł–33.10 zł")]
    [InlineData("9999.99", "10000", "USD", "$9,999.99–$10,000")]
    public void A_range_joins_two_prices_with_an_en_dash(string low, string high, string currencyCode, string expected)
    {
        var actual = formatter.FormatPriceRange(
            decimal.Parse(low, CultureInfo.InvariantCulture),
            decimal.Parse(high, CultureInfo.InvariantCulture),
            currencyCode);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("4.20", "USD", "+$4.20")]
    [InlineData("-4.20", "USD", "−$4.20")]
    [InlineData("0", "USD", "$0.00")]
    [InlineData("0.001", "USD", "+$0.001")]
    [InlineData("-4.20", "EUR", "−€4.20")]
    [InlineData("4.20", "PLN", "+4.20 zł")]
    [InlineData("-4.20", "CHF", "−4.20 CHF")]
    [InlineData("12000", "USD", "+$12,000")]
    public void Signed_amounts_always_show_a_sign_except_zero(string amount, string currencyCode, string expected)
    {
        Assert.Equal(expected, formatter.FormatSignedAmount(decimal.Parse(amount, CultureInfo.InvariantCulture), currencyCode));
    }

    [Theory]
    [InlineData("0", "0.00")]
    [InlineData("31.2", "31.20")]
    [InlineData("1204.5", "1204.50")]
    [InlineData("18450", "18450.00")]
    [InlineData("1234567.891", "1234567.89")]
    [InlineData("0.01", "0.01")]
    [InlineData("0.0004312", "0.0004312")]
    [InlineData("0.00431250", "0.004313")]
    [InlineData("0.004", "0.004")]
    [InlineData("-4.2", "-4.20")]
    [InlineData("-0.0004312", "-0.0004312")]
    [InlineData("9999.995", "10000.00")]
    public void Invariant_amounts_have_no_separators_and_a_point_decimal(string amount, string expected)
    {
        Assert.Equal(expected, formatter.FormatInvariantAmount(decimal.Parse(amount, CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void Results_do_not_depend_on_the_current_culture()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            Assert.Equal("$1,204.50", formatter.FormatPrice(1204.5m));
            Assert.Equal("1204.50", formatter.FormatInvariantAmount(1204.5m));
            Assert.Equal("+4.1%", formatter.FormatChangePercent(4.1m));
            Assert.Equal("1,042.37", formatter.FormatIndexValue(1042.37m));
            Assert.Equal("0.070312", formatter.FormatFloatValue(0.070312m));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}
