using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared.MarketplaceFees;

/// <summary>The fees of one marketplace as the tool pages show them, read from configuration.</summary>
/// <param name="ConfigurationName">The <c>&lt;Name&gt;</c> segment of <c>Marketplaces:&lt;Name&gt;</c>.</param>
/// <param name="Name">The marketplace's display name.</param>
/// <param name="Slug">The marketplace's URL slug.</param>
/// <param name="Schedule">The fees in percent; null when the value is empty or the marketplace is not confirmed.</param>
/// <param name="VerifiedOn">The date someone read the fees on the marketplace's own page, or <see langword="null"/>.</param>
/// <param name="SourceUrl">The page the fees were read from, or <see langword="null"/>.</param>
/// <param name="IsConfirmed">True only when both <paramref name="VerifiedOn"/> and <paramref name="SourceUrl"/> are present; otherwise pages show "fee not confirmed".</param>
public sealed record ToolMarketplaceFee(
    string ConfigurationName,
    string Name,
    string Slug,
    MarketplaceFeeSchedule Schedule,
    DateOnly? VerifiedOn,
    string? SourceUrl,
    bool IsConfirmed);
