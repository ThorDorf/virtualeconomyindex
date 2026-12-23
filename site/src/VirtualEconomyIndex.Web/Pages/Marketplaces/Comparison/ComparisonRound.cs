namespace VirtualEconomyIndex.Web.Pages.Marketplaces.Comparison;

/// <summary>What the two marketplaces are measured on; the resource keys end with these names.</summary>
public enum ComparisonRoundKind
{
    Price,
    SellerFee,
    BuyerFee,
    DepositFee,
    WithdrawalFee,
    Coverage,
}

/// <summary>The marketplace with the better number.</summary>
public enum ComparisonSide
{
    None,
    First,
    Second,
}

/// <summary>One round: the same measure of both marketplaces.</summary>
/// <param name="Kind">What is measured. The price is what an item costs that costs 100 on the dearer marketplace.</param>
/// <param name="First">The number of the first marketplace.</param>
/// <param name="Second">The number of the second marketplace.</param>
/// <param name="Better">The side with the better number; <see cref="ComparisonSide.None"/> for a tie.</param>
public sealed record ComparisonRound(ComparisonRoundKind Kind, decimal First, decimal Second, ComparisonSide Better)
{
    /// <summary>The larger number of the two.</summary>
    public decimal Largest => Math.Max(First, Second);
}
