namespace VirtualEconomyIndex.Data.Fees;

/// <summary>
/// The published fees that one number cannot state, as short texts such as "8%, 6% on high-value items". They are for display
/// only: a fee with a note and no number stays unknown to every calculation.
/// </summary>
/// <param name="Seller">The seller fee in words, when configured.</param>
/// <param name="Buyer">The buyer fee in words, when configured.</param>
/// <param name="Deposit">The deposit fee in words, when configured.</param>
/// <param name="Withdrawal">The withdrawal fee in words, when configured.</param>
public sealed record MarketplaceFeeNotes(string? Seller, string? Buyer, string? Deposit, string? Withdrawal)
{
    public static MarketplaceFeeNotes None { get; } = new(null, null, null, null);
}
