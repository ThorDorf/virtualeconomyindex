using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Domain.Tests.Pricing;

public sealed class PriceTests
{
    private static readonly Money OneDollar = new(100, CurrencyCode.UnitedStatesDollar);
    private static readonly DateTime ObservedAtUtc = new(2027, 1, 1, 11, 55, 0, DateTimeKind.Utc);

    [Fact]
    public void A_valid_price_keeps_its_values()
    {
        Price price = new(OneDollar, "Skinport", ObservedAtUtc);

        Assert.Equal(OneDollar, price.Amount);
        Assert.Equal("Skinport", price.MarketplaceConnectorName);
        Assert.Equal(ObservedAtUtc, price.ObservedAtUtc);
    }

    [Fact]
    public void A_zero_amount_is_allowed() =>
        Assert.Equal(0, new Price(new Money(0, CurrencyCode.UnitedStatesDollar), "Skinport", ObservedAtUtc).Amount.MinorUnits);

    [Fact]
    public void A_negative_amount_throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Price(new Money(-1, CurrencyCode.UnitedStatesDollar), "Skinport", ObservedAtUtc));

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void A_time_that_is_not_Utc_throws(DateTimeKind kind) =>
        Assert.Throws<ArgumentException>(() =>
            new Price(OneDollar, "Skinport", new DateTime(2027, 1, 1, 11, 55, 0, kind)));

    [Fact]
    public void A_blank_marketplace_name_throws() =>
        Assert.Throws<ArgumentException>(() => new Price(OneDollar, " ", ObservedAtUtc));
}
