using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;

namespace VirtualEconomyIndex.Domain.Tests.Calculators.MarketplaceProfit;

public sealed class MarketplaceProfitCalculatorTests
{
    private static MarketplaceFeeSchedule Percentage(
        decimal buyer = 0m, decimal seller = 0m, decimal deposit = 0m, decimal withdrawal = 0m) =>
        new(MarketplaceFeeModel.Percentage, buyer, seller, deposit, withdrawal);

    private static MarketplaceFeeSchedule Steam(decimal buyer = 0m) =>
        new(MarketplaceFeeModel.SteamExact, buyer, 0m, 0m, 0m);

    private static MarketplaceProfitInput Input(
        long buy,
        long sell,
        MarketplaceFeeSchedule buySide,
        MarketplaceFeeSchedule sellSide,
        bool includeWithdrawal = false,
        int quantity = 1) =>
        new(buy, sell, buySide, sellSide, includeWithdrawal, quantity, SteamMarketFeeRates.Default);

    [Fact]
    public void Worked_example_of_the_specification()
    {
        MarketplaceProfitResult result = MarketplaceProfitCalculator.Calculate(
            Input(5000, 5600, Percentage(), Percentage(seller: 2m)));

        Assert.Equal(0, result.BuyerFeeCents);
        Assert.Equal(0, result.DepositFeeCents);
        Assert.Equal(5000, result.CostCents);
        Assert.Equal(112, result.SellerFeeCents);
        Assert.Equal(0, result.WithdrawalFeeCents);
        Assert.Equal(5488, result.ProceedsCents);
        Assert.Equal(488, result.ProfitCents);
        Assert.Equal(9.76m, result.ReturnOnInvestmentPercent);
        Assert.Equal(9.8m, Math.Round(result.ReturnOnInvestmentPercent, 1, MidpointRounding.AwayFromZero));
        Assert.Equal(5103, result.BreakEvenSellPriceCents);
        Assert.False(result.ProceedsAreSteamWalletBalance);
    }

    [Fact]
    public void Buyer_deposit_seller_and_withdrawal_fees_with_withdrawal_included()
    {
        MarketplaceProfitResult result = MarketplaceProfitCalculator.Calculate(
            Input(1000, 2000, Percentage(buyer: 5m, deposit: 2.5m), Percentage(seller: 8m, withdrawal: 1.5m), includeWithdrawal: true));

        Assert.Equal(50, result.BuyerFeeCents);
        Assert.Equal(25, result.DepositFeeCents);
        Assert.Equal(1075, result.CostCents);
        Assert.Equal(160, result.SellerFeeCents);
        Assert.Equal(28, result.WithdrawalFeeCents);
        Assert.Equal(1812, result.ProceedsCents);
        Assert.Equal(737, result.ProfitCents);
        Assert.Equal(68.558m, Math.Round(result.ReturnOnInvestmentPercent, 3, MidpointRounding.AwayFromZero));
        Assert.Equal(1187, result.BreakEvenSellPriceCents);
    }

    [Fact]
    public void Same_fees_without_withdrawal()
    {
        MarketplaceProfitResult result = MarketplaceProfitCalculator.Calculate(
            Input(1000, 2000, Percentage(buyer: 5m, deposit: 2.5m), Percentage(seller: 8m, withdrawal: 1.5m), includeWithdrawal: false));

        Assert.Equal(0, result.WithdrawalFeeCents);
        Assert.Equal(1840, result.ProceedsCents);
        Assert.Equal(1169, result.BreakEvenSellPriceCents);
    }

    [Fact]
    public void Fees_round_half_up()
    {
        MarketplaceProfitResult result = MarketplaceProfitCalculator.Calculate(
            Input(25, 25, Percentage(), Percentage(seller: 2m)));

        Assert.Equal(1, result.SellerFeeCents);
        Assert.Equal(24, result.ProceedsCents);
    }

    [Fact]
    public void Steam_sell_side_uses_the_exact_steam_rule()
    {
        MarketplaceProfitResult result = MarketplaceProfitCalculator.Calculate(
            Input(50, 100, Percentage(), Steam()));

        Assert.Equal(88, result.ProceedsCents);
        Assert.Equal(12, result.SellerFeeCents);
        Assert.Equal(0, result.WithdrawalFeeCents);
        Assert.Equal(38, result.ProfitCents);
        Assert.True(result.ProceedsAreSteamWalletBalance);
        Assert.Equal(57, result.BreakEvenSellPriceCents);
    }

    [Fact]
    public void Steam_sell_side_ignores_include_withdrawal()
    {
        MarketplaceFeeSchedule steamWithWithdrawal = new(MarketplaceFeeModel.SteamExact, 0m, 0m, 0m, 5m);

        MarketplaceProfitResult result = MarketplaceProfitCalculator.Calculate(
            Input(50, 100, Percentage(), steamWithWithdrawal, includeWithdrawal: true));

        Assert.Equal(0, result.WithdrawalFeeCents);
        Assert.Equal(88, result.ProceedsCents);
    }

    [Fact]
    public void Steam_buy_side_ignores_the_schedule_percentages()
    {
        MarketplaceFeeSchedule steamBuy = new(MarketplaceFeeModel.SteamExact, 15m, 0m, 3m, 0m);

        MarketplaceProfitResult result = MarketplaceProfitCalculator.Calculate(
            Input(100, 200, steamBuy, Percentage()));

        Assert.Equal(0, result.BuyerFeeCents);
        Assert.Equal(0, result.DepositFeeCents);
        Assert.Equal(100, result.CostCents);
        Assert.False(result.ProceedsAreSteamWalletBalance);
    }

    [Fact]
    public void A_fee_that_is_not_known_is_left_out()
    {
        MarketplaceFeeSchedule unknown = new(MarketplaceFeeModel.Percentage, null, null, null, null);

        MarketplaceProfitResult result = MarketplaceProfitCalculator.Calculate(
            Input(5000, 5600, unknown, unknown, includeWithdrawal: true));

        Assert.Equal(600, result.ProfitCents);
        Assert.Equal(5000, result.BreakEvenSellPriceCents);
    }

    [Fact]
    public void Steam_sell_price_below_the_minimum_throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MarketplaceProfitCalculator.Calculate(Input(50, 2, Percentage(), Steam())));
    }

    [Fact]
    public void Equal_marketplaces_are_allowed()
    {
        MarketplaceFeeSchedule schedule = Percentage(buyer: 1m, seller: 2m);

        MarketplaceProfitResult result = MarketplaceProfitCalculator.Calculate(Input(1000, 1000, schedule, schedule));

        Assert.Equal(10, result.BuyerFeeCents);
        Assert.Equal(1010, result.CostCents);
    }

    [Fact]
    public void A_loss_gives_negative_profit_and_return()
    {
        MarketplaceProfitResult result = MarketplaceProfitCalculator.Calculate(
            Input(1000, 800, Percentage(), Percentage(seller: 10m)));

        Assert.Equal(-280, result.ProfitCents);
        Assert.Equal(-28m, result.ReturnOnInvestmentPercent);
    }

    [Fact]
    public void Quantity_multiplies_the_totals()
    {
        MarketplaceProfitResult result = MarketplaceProfitCalculator.Calculate(
            Input(5000, 5600, Percentage(), Percentage(seller: 2m), quantity: 3));

        Assert.Equal(15000, result.TotalCostCents);
        Assert.Equal(16464, result.TotalProceedsCents);
        Assert.Equal(1464, result.TotalProfitCents);
        Assert.Equal(5000, result.CostCents);
    }

    [Fact]
    public void Break_even_above_the_maximum_price_is_null()
    {
        MarketplaceProfitResult result = MarketplaceProfitCalculator.Calculate(
            Input(100_000_000, 100_000_000, Percentage(), Percentage(seller: 10m)));

        Assert.Null(result.BreakEvenSellPriceCents);
    }

    [Theory]
    [InlineData(0, 100, 1)]
    [InlineData(100_000_001, 100, 1)]
    [InlineData(100, 0, 1)]
    [InlineData(100, 100_000_001, 1)]
    [InlineData(100, 100, 0)]
    [InlineData(100, 100, 1001)]
    public void Out_of_range_prices_and_quantities_throw(long buy, long sell, int quantity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MarketplaceProfitCalculator.Calculate(Input(buy, sell, Percentage(), Percentage(), quantity: quantity)));
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(100)]
    [InlineData(150)]
    public void A_fee_percent_outside_zero_to_below_one_hundred_throws(double percent)
    {
        decimal value = (decimal)percent;
        Assert.Throws<ArgumentOutOfRangeException>(() => Percentage(buyer: value));
        Assert.Throws<ArgumentOutOfRangeException>(() => Percentage(seller: value));
        Assert.Throws<ArgumentOutOfRangeException>(() => Percentage(deposit: value));
        Assert.Throws<ArgumentOutOfRangeException>(() => Percentage(withdrawal: value));
    }
}
