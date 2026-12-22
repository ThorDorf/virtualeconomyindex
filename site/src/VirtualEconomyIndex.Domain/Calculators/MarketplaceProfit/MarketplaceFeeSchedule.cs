namespace VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;

/// <summary>The fees of one marketplace (product specification section 5.3). Every percentage is from 0 to below 100, or null when the fee is not known: a missing fee is never 0.</summary>
/// <param name="FeeModel">How the fees are charged.</param>
/// <param name="BuyerFeePercent">Fee added to the buyer's price.</param>
/// <param name="SellerFeePercent">Fee taken from the seller's price.</param>
/// <param name="DepositFeePercent">Fee added when funds are deposited to buy.</param>
/// <param name="WithdrawalFeePercent">Fee taken when proceeds are withdrawn.</param>
public sealed record MarketplaceFeeSchedule(
    MarketplaceFeeModel FeeModel,
    decimal? BuyerFeePercent,
    decimal? SellerFeePercent,
    decimal? DepositFeePercent,
    decimal? WithdrawalFeePercent)
{
    /// <summary>Fee added to the buyer's price.</summary>
    public decimal? BuyerFeePercent { get; } = ValidatePercent(BuyerFeePercent, nameof(BuyerFeePercent));

    /// <summary>Fee taken from the seller's price.</summary>
    public decimal? SellerFeePercent { get; } = ValidatePercent(SellerFeePercent, nameof(SellerFeePercent));

    /// <summary>Fee added when funds are deposited to buy.</summary>
    public decimal? DepositFeePercent { get; } = ValidatePercent(DepositFeePercent, nameof(DepositFeePercent));

    /// <summary>Fee taken when proceeds are withdrawn.</summary>
    public decimal? WithdrawalFeePercent { get; } = ValidatePercent(WithdrawalFeePercent, nameof(WithdrawalFeePercent));

    private static decimal? ValidatePercent(decimal? percent, string parameterName)
    {
        if (percent is < 0m or >= 100m)
        {
            throw new ArgumentOutOfRangeException(parameterName, percent, "A fee percent must be from 0 to below 100.");
        }

        return percent;
    }
}
