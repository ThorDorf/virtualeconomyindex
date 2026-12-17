namespace VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;

/// <summary>Cost, proceeds and profit of one item, every fee as its own line, and the totals for the quantity.</summary>
/// <param name="BuyerFeeCents">Buyer fee on the buy side.</param>
/// <param name="DepositFeeCents">Deposit fee on the buy side.</param>
/// <param name="CostCents">Buy price plus buy-side fees.</param>
/// <param name="SellerFeeCents">Seller fee on the sell side.</param>
/// <param name="WithdrawalFeeCents">Withdrawal fee on the sell side, 0 when not included.</param>
/// <param name="ProceedsCents">What the seller keeps.</param>
/// <param name="ProfitCents">Proceeds minus cost; negative for a loss.</param>
/// <param name="ReturnOnInvestmentPercent">Profit times 100 divided by cost, unrounded.</param>
/// <param name="BreakEvenSellPriceCents">Lowest sell price that covers the cost, or null when above the maximum price.</param>
/// <param name="ProceedsAreSteamWalletBalance">True when the proceeds are Steam wallet balance that cannot be cashed out.</param>
/// <param name="TotalCostCents">Cost times quantity.</param>
/// <param name="TotalProceedsCents">Proceeds times quantity.</param>
/// <param name="TotalProfitCents">Profit times quantity.</param>
public sealed record MarketplaceProfitResult(
    long BuyerFeeCents,
    long DepositFeeCents,
    long CostCents,
    long SellerFeeCents,
    long WithdrawalFeeCents,
    long ProceedsCents,
    long ProfitCents,
    decimal ReturnOnInvestmentPercent,
    long? BreakEvenSellPriceCents,
    bool ProceedsAreSteamWalletBalance,
    long TotalCostCents,
    long TotalProceedsCents,
    long TotalProfitCents);
