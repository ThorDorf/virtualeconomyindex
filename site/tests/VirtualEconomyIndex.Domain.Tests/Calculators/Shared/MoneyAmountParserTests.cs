using VirtualEconomyIndex.Domain.Calculators.Shared;

namespace VirtualEconomyIndex.Domain.Tests.Calculators.Shared;

public sealed class MoneyAmountParserTests
{
    [Theory]
    [InlineData("1", 100)]
    [InlineData("1.5", 150)]
    [InlineData("0,03", 3)]
    [InlineData("1000000.00", 100000000)]
    [InlineData("$1.20", 120)]
    [InlineData("  $12,34  ", 1234)]
    [InlineData("0.01", 1)]
    [InlineData("0", 0)]
    [InlineData("1234567", 123456700)]
    public void TryParseCents_accepts_valid_money_text(string text, long expectedCents)
    {
        var parsed = MoneyAmountParser.TryParseCents(text, out var cents);

        Assert.True(parsed);
        Assert.Equal(expectedCents, cents);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("1.234")]
    [InlineData("1,2,3")]
    [InlineData("-1")]
    [InlineData("+1")]
    [InlineData("1e3")]
    [InlineData("1 000")]
    [InlineData("1.2.3")]
    [InlineData("$")]
    [InlineData("$$1")]
    [InlineData("1000000000000000000")]
    public void TryParseCents_rejects_malformed_money_text(string text)
    {
        var parsed = MoneyAmountParser.TryParseCents(text, out _);

        Assert.False(parsed);
    }

    [Fact]
    public void TryParseCents_rejects_null()
    {
        var parsed = MoneyAmountParser.TryParseCents(null, out var cents);

        Assert.False(parsed);
        Assert.Equal(0, cents);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(100_000_000, true)]
    [InlineData(100_000_001, false)]
    [InlineData(-1, false)]
    public void IsInRange_is_inclusive_at_both_ends(long cents, bool expected)
    {
        Assert.Equal(expected, MoneyAmountParser.IsInRange(cents));
    }

    [Fact]
    public void Range_constants_match_the_specification()
    {
        Assert.Equal(1, MoneyAmountParser.MinimumCents);
        Assert.Equal(100_000_000, MoneyAmountParser.MaximumCents);
    }
}
