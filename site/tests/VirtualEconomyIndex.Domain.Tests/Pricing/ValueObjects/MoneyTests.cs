using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Domain.Tests.Pricing;

public sealed class MoneyTests
{
    private static readonly CurrencyCode Dollar = CurrencyCode.UnitedStatesDollar;

    [Theory]
    [InlineData(31.205, 3121)]
    [InlineData(1.015, 102)]
    [InlineData(-1.015, -102)]
    [InlineData(0.004, 0)]
    public void FromDecimal_rounds_half_away_from_zero(double amount, long expectedMinorUnits) =>
        Assert.Equal(expectedMinorUnits, Money.FromDecimal((decimal)amount, Dollar).MinorUnits);

    [Fact]
    public void ToDecimal_divides_by_one_hundred() =>
        Assert.Equal(31.21m, new Money(3121, Dollar).ToDecimal());

    [Fact]
    public void Addition_and_subtraction_work_in_one_currency()
    {
        Money sum = new Money(150, Dollar) + new Money(275, Dollar);
        Money difference = new Money(150, Dollar) - new Money(275, Dollar);

        Assert.Equal(new Money(425, Dollar), sum);
        Assert.Equal(new Money(-125, Dollar), difference);
    }

    [Fact]
    public void Adding_two_currencies_throws() =>
        Assert.Throws<InvalidOperationException>(() => new Money(100, Dollar) + new Money(100, CurrencyCode.Euro));

    [Fact]
    public void Subtracting_two_currencies_throws() =>
        Assert.Throws<InvalidOperationException>(() => new Money(100, Dollar) - new Money(100, CurrencyCode.Euro));

    [Theory]
    [InlineData(1005, 0.5, 503)]
    [InlineData(1000, 0.92, 920)]
    [InlineData(-1005, 0.5, -503)]
    public void Multiply_rounds_half_away_from_zero(long minorUnits, double factor, long expected) =>
        Assert.Equal(expected, new Money(minorUnits, Dollar).Multiply((decimal)factor).MinorUnits);

    [Theory]
    [InlineData(1.005, 1.01)]
    [InlineData(2.994, 2.99)]
    [InlineData(-1.005, -1.01)]
    public void RoundToMinorUnits_gives_two_decimals(double amount, double expected) =>
        Assert.Equal((decimal)expected, Money.RoundToMinorUnits((decimal)amount));

    [Fact]
    public void Comparison_orders_by_minor_units()
    {
        Money smaller = new(100, Dollar);
        Money larger = new(200, Dollar);

        Assert.True(smaller < larger);
        Assert.True(larger > smaller);
        Assert.True(smaller <= new Money(100, Dollar));
        Assert.True(larger >= smaller);
        Assert.Equal(0, smaller.CompareTo(smaller));
        Assert.Equal(-1, Math.Sign(smaller.CompareTo(larger)));
    }

    [Fact]
    public void Comparing_two_currencies_throws() =>
        Assert.Throws<InvalidOperationException>(() => new Money(100, Dollar).CompareTo(new Money(100, CurrencyCode.Euro)));
}
