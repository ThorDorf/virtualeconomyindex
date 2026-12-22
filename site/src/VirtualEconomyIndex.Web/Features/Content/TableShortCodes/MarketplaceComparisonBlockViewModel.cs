using VirtualEconomyIndex.Web.Components.MarketplaceComparisonTable;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary>The marketplace comparison of one variant inside an editorial page.</summary>
public sealed record MarketplaceComparisonBlockViewModel(
    string ItemName,
    IReadOnlyList<MarketplaceOffer> Offers,
    string MethodologyUrl);
