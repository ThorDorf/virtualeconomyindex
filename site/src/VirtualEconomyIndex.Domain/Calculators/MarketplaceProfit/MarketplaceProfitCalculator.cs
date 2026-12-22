using VirtualEconomyIndex.Domain.Calculators.Shared;
using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;

namespace VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;

/// <summary>Profit of buying on one marketplace and selling on another (product specification section 5.3).</summary>
public static class MarketplaceProfitCalculator
{
    /// <summary>The lowest quantity accepted.</summary>
    public const int MinimumQuantity = 1;

    /// <summary>The highest quantity accepted.</summary>
    public const int MaximumQuantity = 1_000;

    /// <summary>
    /// Calculates cost, proceeds, profit, return on investment and break-even sell price. A fee that is not known (null in the
    /// schedule) is left out, so the caller must say which fees are not confirmed.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A price or the quantity is out of range, or a Steam sell price is below the Steam minimum.</exception>
    public static MarketplaceProfitResult Calculate(MarketplaceProfitInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(input.BuyMarketplace);
        ArgumentNullException.ThrowIfNull(input.SellMarketplace);
        ArgumentNullException.ThrowIfNull(input.SteamRates);
        ValidatePrice(input.BuyPriceCents, nameof(input.BuyPriceCents));
        ValidatePrice(input.SellPriceCents, nameof(input.SellPriceCents));
        ArgumentOutOfRangeException.ThrowIfLessThan(input.Quantity, MinimumQuantity);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(input.Quantity, MaximumQuantity);

        long buy = input.BuyPriceCents;
        long sell = input.SellPriceCents;
        MarketplaceFeeSchedule buySide = input.BuyMarketplace;
        MarketplaceFeeSchedule sellSide = input.SellMarketplace;

        long buyerFeeCents = 0;
        long depositFeeCents = 0;
        if (buySide.FeeModel == MarketplaceFeeModel.Percentage)
        {
            buyerFeeCents = CentRounding.PercentOf(buy, buySide.BuyerFeePercent ?? 0m);
            depositFeeCents = CentRounding.PercentOf(buy, buySide.DepositFeePercent ?? 0m);
        }

        long costCents = buy + buyerFeeCents + depositFeeCents;

        long sellerFeeCents;
        long withdrawalFeeCents = 0;
        long proceedsCents;
        bool isWalletBalance = false;
        if (sellSide.FeeModel == MarketplaceFeeModel.SteamExact)
        {
            proceedsCents = SteamMarketFeeCalculator.FromBuyerPrice(sell, input.SteamRates).SellerReceivesCents;
            sellerFeeCents = sell - proceedsCents;
            isWalletBalance = true;
        }
        else
        {
            sellerFeeCents = CentRounding.PercentOf(sell, sellSide.SellerFeePercent ?? 0m);
            long afterSellerFee = sell - sellerFeeCents;
            if (input.IncludeWithdrawal)
            {
                withdrawalFeeCents = CentRounding.PercentOf(afterSellerFee, sellSide.WithdrawalFeePercent ?? 0m);
            }

            proceedsCents = afterSellerFee - withdrawalFeeCents;
        }

        long profitCents = proceedsCents - costCents;
        decimal returnOnInvestmentPercent = profitCents * 100m / costCents;

        return new MarketplaceProfitResult(
            buyerFeeCents,
            depositFeeCents,
            costCents,
            sellerFeeCents,
            withdrawalFeeCents,
            proceedsCents,
            profitCents,
            returnOnInvestmentPercent,
            BreakEven(costCents, sellSide, input),
            isWalletBalance,
            costCents * input.Quantity,
            proceedsCents * input.Quantity,
            profitCents * input.Quantity);
    }

    /// <summary>
    /// The lowest sell price that covers the cost. For a percentage sell side it divides the cost by the unrounded
    /// retention factors, <c>cost ÷ ((1 − seller rate) × (1 − withdrawal rate))</c>, and rounds up. It uses unrounded
    /// fee amounts on purpose, so that the worked example of the specification (51.03) holds.
    /// </summary>
    private static long? BreakEven(long costCents, MarketplaceFeeSchedule sellSide, MarketplaceProfitInput input)
    {
        long breakEven;
        if (sellSide.FeeModel == MarketplaceFeeModel.SteamExact)
        {
            breakEven = SteamMarketFeeCalculator.FromSellerProceeds(costCents, input.SteamRates).BuyerPaysCents;
        }
        else
        {
            decimal sellerRate = (sellSide.SellerFeePercent ?? 0m) / 100m;
            decimal withdrawalRate = input.IncludeWithdrawal ? (sellSide.WithdrawalFeePercent ?? 0m) / 100m : 0m;
            decimal retained = (1m - sellerRate) * (1m - withdrawalRate);
            decimal ceiling = decimal.Ceiling(costCents / retained);
            if (ceiling > MoneyAmountParser.MaximumCents)
            {
                return null;
            }

            breakEven = (long)ceiling;
        }

        return breakEven > MoneyAmountParser.MaximumCents ? null : breakEven;
    }

    private static void ValidatePrice(long cents, string parameterName)
    {
        if (!MoneyAmountParser.IsInRange(cents))
        {
            throw new ArgumentOutOfRangeException(parameterName, cents, "A price must be from 0.01 to 1,000,000.00.");
        }
    }
}
