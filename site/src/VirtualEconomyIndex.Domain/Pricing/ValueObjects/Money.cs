namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>An amount of money in minor units (hundredths) of one currency.</summary>
public readonly record struct Money(long MinorUnits, CurrencyCode Currency) : IComparable<Money>
{
    private const decimal MinorUnitsPerUnit = 100m;

    public static Money FromDecimal(decimal amount, CurrencyCode currency) =>
        new((long)Math.Round(amount * MinorUnitsPerUnit, 0, MidpointRounding.AwayFromZero), currency);

    public static decimal RoundToMinorUnits(decimal amount) =>
        Math.Round(amount, 2, MidpointRounding.AwayFromZero);

    public static Money operator +(Money left, Money right)
    {
        RequireSameCurrency(left, right);
        return new Money(checked(left.MinorUnits + right.MinorUnits), left.Currency);
    }

    public static Money operator -(Money left, Money right)
    {
        RequireSameCurrency(left, right);
        return new Money(checked(left.MinorUnits - right.MinorUnits), left.Currency);
    }

    public static bool operator <(Money left, Money right) => left.CompareTo(right) < 0;

    public static bool operator >(Money left, Money right) => left.CompareTo(right) > 0;

    public static bool operator <=(Money left, Money right) => left.CompareTo(right) <= 0;

    public static bool operator >=(Money left, Money right) => left.CompareTo(right) >= 0;

    public decimal ToDecimal() => MinorUnits / MinorUnitsPerUnit;

    public Money Multiply(decimal factor) =>
        new((long)Math.Round(MinorUnits * factor, 0, MidpointRounding.AwayFromZero), Currency);

    public int CompareTo(Money other)
    {
        RequireSameCurrency(this, other);
        return MinorUnits.CompareTo(other.MinorUnits);
    }

    public override string ToString() => $"{ToDecimal():0.00} {Currency}";

    private static void RequireSameCurrency(Money left, Money right)
    {
        if (left.Currency != right.Currency)
        {
            throw new InvalidOperationException(
                $"Money in {left.Currency} cannot be combined with money in {right.Currency}.");
        }
    }
}
