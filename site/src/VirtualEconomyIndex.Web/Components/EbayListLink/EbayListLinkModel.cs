using VirtualEconomyIndex.Web.Features.Affiliates.Links;

namespace VirtualEconomyIndex.Web.Components.EbayListLink;

/// <summary>The link and the name of what it finds.</summary>
public sealed record EbayListLinkModel(string Name, OutboundMarketplaceLink Link);
