using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;
using VirtualEconomyIndex.Domain.Fees;

namespace VirtualEconomyIndex.Web.Pages.EditorialBlocks.Figures;

/// <summary>What the seller pays on one marketplace for a sale at <see cref="SellerFees.SalePriceCents"/>.</summary>
public sealed record SellerFee(string MarketplaceName, long FeeCents);

/// <summary>The figure <c>seller-fees</c>: the marketplaces whose seller fee is confirmed, the lowest fee first.</summary>
/// <param name="Fees">One entry for each marketplace.</param>
/// <param name="CheckedOn">The date of the oldest check among them.</param>
public sealed record SellerFees(IReadOnlyList<SellerFee> Fees, DateOnly CheckedOn)
{
    /// <summary>The price of the example sale, 100 dollars, so that a fee in dollars reads as a percentage.</summary>
    public const long SalePriceCents = 100_00;

    /// <summary>The figure for <paramref name="marketplaces"/>, or null when no seller fee is confirmed.</summary>
    public static SellerFees? Create(IEnumerable<MarketplaceListEntryReadModel> marketplaces)
    {
        ArgumentNullException.ThrowIfNull(marketplaces);

        var confirmed = marketplaces
            .Where(marketplace => marketplace.Fees is { IsConfirmed: true, VerifiedOn: not null })
            .Select(marketplace => (
                marketplace.Name,
                CheckedOn: marketplace.Fees.VerifiedOn!.Value,
                ProceedsCents: SellerProceedsCalculator.SellerProceedsCents(SalePriceCents, marketplace.Fees.Schedule, SteamMarketFeeRates.Default)))
            .Where(entry => entry.ProceedsCents is not null)
            .ToList();
        return confirmed.Count == 0
            ? null
            : new SellerFees(
                [.. confirmed.Select(entry => new SellerFee(entry.Name, SalePriceCents - entry.ProceedsCents!.Value)).OrderBy(fee => fee.FeeCents).ThenBy(fee => fee.MarketplaceName, StringComparer.Ordinal)],
                confirmed.Min(entry => entry.CheckedOn));
    }
}
