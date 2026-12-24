using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;

namespace VirtualEconomyIndex.Data.Fees;

/// <summary>The configured fees of one marketplace and where they come from.</summary>
/// <param name="ConnectorName">The name used in the configuration keys <c>Marketplaces:&lt;Name&gt;</c>.</param>
/// <param name="Schedule">The fees. A fee is null when its value is empty or the marketplace is not confirmed.</param>
/// <param name="Notes">The fees in words, for a fee that varies. All null when the marketplace is not confirmed.</param>
/// <param name="VerifiedOn">The day the fees were checked against the source, when configured.</param>
/// <param name="SourceUrl">The page that states the fees, when configured.</param>
/// <param name="IsConfirmed">True only when both <paramref name="VerifiedOn"/> and <paramref name="SourceUrl"/> are configured.</param>
/// <param name="HighestSellerFeePercent">The seller fee or, when it varies, the highest one the marketplace names, so that what is left is never promised too high; null when not known.</param>
public sealed record MarketplaceFeeSettings(
    string ConnectorName,
    MarketplaceFeeSchedule Schedule,
    MarketplaceFeeNotes Notes,
    DateOnly? VerifiedOn,
    string? SourceUrl,
    bool IsConfirmed,
    decimal? HighestSellerFeePercent = null);
