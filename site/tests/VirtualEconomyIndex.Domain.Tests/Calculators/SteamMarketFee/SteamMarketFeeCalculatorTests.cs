using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;

namespace VirtualEconomyIndex.Domain.Tests.Calculators.SteamMarketFee;

public sealed class SteamMarketFeeCalculatorTests
{
    [Theory]
    [InlineData(3, 1, 1, 1, 3)]
    [InlineData(4, 2, 1, 1, 4)]
    [InlineData(5, 3, 1, 1, 5)]
    [InlineData(12, 10, 1, 1, 12)]
    [InlineData(21, 19, 1, 1, 21)]
    [InlineData(22, 19, 1, 1, 21)]
    [InlineData(23, 20, 1, 2, 23)]
    [InlineData(25, 22, 1, 2, 25)]
    [InlineData(45, 39, 1, 3, 43)]
    [InlineData(100, 88, 4, 8, 100)]
    [InlineData(115, 100, 5, 10, 115)]
    [InlineData(150, 131, 6, 13, 150)]
    [InlineData(230, 200, 10, 20, 230)]
    [InlineData(1000, 870, 43, 87, 1000)]
    [InlineData(2875, 2500, 125, 250, 2875)]
    [InlineData(10000, 8697, 434, 869, 10000)]
    [InlineData(123456, 107354, 5367, 10735, 123456)]
    [InlineData(100000000, 86956522, 4347826, 8695652, 100000000)]
    public void FromBuyerPrice_default_rates_gives_the_listed_split(
        long buyerPriceCents,
        long sellerReceivesCents,
        long steamFeeCents,
        long publisherFeeCents,
        long actualBuyerPriceCents)
    {
        SteamMarketFeeBreakdown breakdown = SteamMarketFeeCalculator.FromBuyerPrice(buyerPriceCents, SteamMarketFeeRates.Default);

        Assert.Equal(sellerReceivesCents, breakdown.SellerReceivesCents);
        Assert.Equal(steamFeeCents, breakdown.SteamFeeCents);
        Assert.Equal(publisherFeeCents, breakdown.PublisherFeeCents);
        Assert.Equal(actualBuyerPriceCents, breakdown.BuyerPaysCents);
    }

    [Theory]
    [InlineData(1, 1, 1, 3)]
    [InlineData(9, 1, 1, 11)]
    [InlineData(10, 1, 1, 12)]
    [InlineData(19, 1, 1, 21)]
    [InlineData(20, 1, 2, 23)]
    [InlineData(39, 1, 3, 43)]
    [InlineData(40, 2, 4, 46)]
    [InlineData(88, 4, 8, 100)]
    [InlineData(131, 6, 13, 150)]
    [InlineData(2500, 125, 250, 2875)]
    [InlineData(100000000, 5000000, 10000000, 115000000)]
    public void FromSellerProceeds_default_rates_gives_the_listed_fees(
        long sellerReceivesCents,
        long steamFeeCents,
        long publisherFeeCents,
        long buyerPaysCents)
    {
        SteamMarketFeeBreakdown breakdown = SteamMarketFeeCalculator.FromSellerProceeds(sellerReceivesCents, SteamMarketFeeRates.Default);

        Assert.Equal(sellerReceivesCents, breakdown.SellerReceivesCents);
        Assert.Equal(steamFeeCents, breakdown.SteamFeeCents);
        Assert.Equal(publisherFeeCents, breakdown.PublisherFeeCents);
        Assert.Equal(buyerPaysCents, breakdown.BuyerPaysCents);
    }

    [Fact]
    public void MinimumBuyerPriceCents_default_rates_is_3()
    {
        Assert.Equal(3L, SteamMarketFeeCalculator.MinimumBuyerPriceCents(SteamMarketFeeRates.Default));
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void FromBuyerPrice_below_the_minimum_throws(long buyerPriceCents)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SteamMarketFeeCalculator.FromBuyerPrice(buyerPriceCents, SteamMarketFeeRates.Default));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void FromSellerProceeds_below_1_throws(long sellerReceivesCents)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SteamMarketFeeCalculator.FromSellerProceeds(sellerReceivesCents, SteamMarketFeeRates.Default));
    }

    [Fact]
    public void FromBuyerPrice_every_price_from_3_to_5000_gives_the_largest_seller_proceeds_that_fit()
    {
        for (long price = 3; price <= 5_000; price++)
        {
            SteamMarketFeeBreakdown breakdown = SteamMarketFeeCalculator.FromBuyerPrice(price, SteamMarketFeeRates.Default);
            SteamMarketFeeBreakdown next = SteamMarketFeeCalculator.FromSellerProceeds(breakdown.SellerReceivesCents + 1, SteamMarketFeeRates.Default);

            Assert.True(breakdown.BuyerPaysCents <= price, $"Price {price}: {breakdown.BuyerPaysCents} is above the price.");
            Assert.True(next.BuyerPaysCents > price, $"Price {price}: seller proceeds {next.SellerReceivesCents} would still fit.");
        }
    }

    [Fact]
    public void EffectiveFeePercent_buyer_price_100_is_exactly_12()
    {
        SteamMarketFeeBreakdown breakdown = SteamMarketFeeCalculator.FromBuyerPrice(100, SteamMarketFeeRates.Default);

        Assert.Equal(12m, breakdown.EffectiveFeePercent);
        Assert.Equal(12L, breakdown.TotalFeeCents);
    }

    [Fact]
    public void Multiply_the_100_row_by_3_gives_264_12_24_300()
    {
        SteamMarketFeeBreakdown single = SteamMarketFeeCalculator.FromBuyerPrice(100, SteamMarketFeeRates.Default);

        SteamMarketFeeBreakdown total = SteamMarketFeeCalculator.Multiply(single, 3);

        Assert.Equal(264L, total.SellerReceivesCents);
        Assert.Equal(12L, total.SteamFeeCents);
        Assert.Equal(24L, total.PublisherFeeCents);
        Assert.Equal(300L, total.BuyerPaysCents);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1001)]
    public void Multiply_quantity_outside_1_to_1000_throws(int quantity)
    {
        SteamMarketFeeBreakdown single = SteamMarketFeeCalculator.FromSellerProceeds(100, SteamMarketFeeRates.Default);

        Assert.Throws<ArgumentOutOfRangeException>(() => SteamMarketFeeCalculator.Multiply(single, quantity));
    }

    [Fact]
    public void FromSellerProceeds_publisher_rate_0_still_charges_the_minimum_of_one_cent()
    {
        SteamMarketFeeBreakdown breakdown = SteamMarketFeeCalculator.FromSellerProceeds(100, new SteamMarketFeeRates(5m, 0m));

        Assert.Equal(5L, breakdown.SteamFeeCents);
        Assert.Equal(1L, breakdown.PublisherFeeCents);
        Assert.Equal(106L, breakdown.BuyerPaysCents);
    }

    [Theory]
    [InlineData(-0.1, 10)]
    [InlineData(100.1, 10)]
    [InlineData(5, -0.1)]
    [InlineData(5, 100.1)]
    public void Rates_outside_0_to_100_throw(double steamFeePercent, double publisherFeePercent)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SteamMarketFeeRates((decimal)steamFeePercent, (decimal)publisherFeePercent));
    }

    [Fact]
    public void Default_rates_are_5_and_10_percent()
    {
        Assert.Equal(5m, SteamMarketFeeRates.Default.SteamFeePercent);
        Assert.Equal(10m, SteamMarketFeeRates.Default.PublisherFeePercent);
    }
}
