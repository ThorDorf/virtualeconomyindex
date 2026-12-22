using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;
using VirtualEconomyIndex.Domain.Fees;

namespace VirtualEconomyIndex.Domain.Tests.Fees;

public sealed class SellerProceedsCalculatorTests
{
    private static MarketplaceFeeSchedule Percentage(decimal buyerFeePercent, decimal sellerFeePercent)
        => new(MarketplaceFeeModel.Percentage, buyerFeePercent, sellerFeePercent, 0m, 0m);

    private static MarketplaceFeeSchedule SteamExact() => new(MarketplaceFeeModel.SteamExact, 0m, 15m, 0m, 0m);

    [Theory]
    [InlineData(3085L, 2, 3147L)]
    [InlineData(3120L, 0, 3120L)]
    public void TotalBuyerPriceAddsTheBuyerFee(long listedPriceCents, int buyerFeePercent, long expectedCents)
    {
        Assert.Equal(expectedCents, SellerProceedsCalculator.TotalBuyerPriceCents(listedPriceCents, Percentage(buyerFeePercent, 0m)));
    }

    [Fact]
    public void TotalBuyerPriceOfSteamExactIsTheListedPrice()
    {
        Assert.Equal(3540L, SellerProceedsCalculator.TotalBuyerPriceCents(3540L, SteamExact()));
    }

    [Theory]
    [InlineData(3120L, 8, 2870L)]
    [InlineData(3085L, 6, 2900L)]
    [InlineData(3210L, 10, 2889L)]
    public void SellerProceedsSubtractTheSellerFee(long listedPriceCents, int sellerFeePercent, long expectedCents)
    {
        long? proceeds = SellerProceedsCalculator.SellerProceedsCents(listedPriceCents, Percentage(0m, sellerFeePercent), SteamMarketFeeRates.Default);

        Assert.Equal(expectedCents, proceeds);
    }

    [Fact]
    public void SellerProceedsOfSteamExactUseTheSteamRule()
    {
        long? proceeds = SellerProceedsCalculator.SellerProceedsCents(3540L, SteamExact(), SteamMarketFeeRates.Default);

        Assert.Equal(3079L, proceeds);
    }

    [Fact]
    public void SellerProceedsOfSteamExactBelowTheMinimumAreNull()
    {
        Assert.Null(SellerProceedsCalculator.SellerProceedsCents(2L, SteamExact(), SteamMarketFeeRates.Default));
    }

    [Fact]
    public void AnUnknownFeeGivesNoAmount()
    {
        var unknown = new MarketplaceFeeSchedule(MarketplaceFeeModel.Percentage, null, null, null, null);

        Assert.Null(SellerProceedsCalculator.TotalBuyerPriceCents(3120L, unknown));
        Assert.Null(SellerProceedsCalculator.SellerProceedsCents(3120L, unknown, SteamMarketFeeRates.Default));
    }

    [Fact]
    public void NegativePriceThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SellerProceedsCalculator.TotalBuyerPriceCents(-1L, Percentage(0m, 0m)));
        Assert.Throws<ArgumentOutOfRangeException>(() => SellerProceedsCalculator.SellerProceedsCents(-1L, Percentage(0m, 0m), SteamMarketFeeRates.Default));
    }
}
