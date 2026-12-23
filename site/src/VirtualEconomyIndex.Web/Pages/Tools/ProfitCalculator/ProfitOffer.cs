using VirtualEconomyIndex.Web.Pages.Tools.Shared.MarketplaceFees;

namespace VirtualEconomyIndex.Web.Pages.Tools.ProfitCalculator;

/// <summary>What an item costs, or leaves after the fee, on one marketplace.</summary>
/// <param name="Marketplace">The marketplace with its fees.</param>
/// <param name="Cents">The lowest price with the buyer fee, or what a sale at that price leaves.</param>
/// <param name="Url">The same trade with this marketplace on this side.</param>
/// <param name="IsCurrent">Whether the trade uses it now.</param>
public sealed record ProfitOffer(ToolMarketplaceFee Marketplace, long Cents, string Url, bool IsCurrent);
