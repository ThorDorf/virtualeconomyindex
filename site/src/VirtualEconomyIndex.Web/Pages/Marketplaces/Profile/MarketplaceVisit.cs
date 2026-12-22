using VirtualEconomyIndex.Web.Features.Affiliates.Links;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;

/// <summary>The button that leaves the site for a marketplace: what <c>_VisitButton.cshtml</c> prints.</summary>
public sealed record MarketplaceVisit(string MarketplaceName, OutboundMarketplaceLink Link);
