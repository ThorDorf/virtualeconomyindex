using VirtualEconomyIndex.Ingestion.ExchangeRates;
using VirtualEconomyIndex.Worker.Jobs.ExchangeRateImportJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ExchangeRateImportJob;

public sealed class ExchangeRateConversionTests
{
    private static readonly DateOnly Date = new(2026, 12, 17);

    private static readonly EuroReferenceRate[] Rates =
    [
        new(Date, "EUR", 1m),
        new(Date, "USD", 1.0711m),
        new(Date, "DKK", 7.4601m),
    ];

    [Fact]
    public void TheEuroIsOneDividedByTheDollarRateOfTheSameDate()
    {
        var converted = ExchangeRateConversion.ToDollarBased(Rates);

        var euro = Assert.Single(converted, rate => rate.CurrencyCode == "EUR");
        Assert.Equal(Math.Round(1m / 1.0711m, 8, MidpointRounding.AwayFromZero), euro.UnitsPerUnitedStatesDollar);
        Assert.Equal(0.93361964m, euro.UnitsPerUnitedStatesDollar);
    }

    [Fact]
    public void TheKroneIsItsEuroRateDividedByTheDollarRate()
    {
        var converted = ExchangeRateConversion.ToDollarBased(Rates);

        var krone = Assert.Single(converted, rate => rate.CurrencyCode == "DKK");
        Assert.Equal(Math.Round(7.4601m / 1.0711m, 8, MidpointRounding.AwayFromZero), krone.UnitsPerUnitedStatesDollar);
    }

    [Fact]
    public void TheDollarIsExactlyOne()
    {
        var converted = ExchangeRateConversion.ToDollarBased(Rates);

        Assert.Equal(1m, Assert.Single(converted, rate => rate.CurrencyCode == "USD").UnitsPerUnitedStatesDollar);
    }

    [Fact]
    public void ADateWithoutADollarRateIsSkipped()
    {
        var other = new DateOnly(2026, 12, 16);
        var converted = ExchangeRateConversion.ToDollarBased([.. Rates, new EuroReferenceRate(other, "EUR", 1m), new EuroReferenceRate(other, "DKK", 7.46m)]);

        Assert.All(converted, rate => Assert.Equal(Date, rate.RateDate));
    }
}
