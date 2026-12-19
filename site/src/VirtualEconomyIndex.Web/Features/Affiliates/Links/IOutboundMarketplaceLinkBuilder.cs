using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Links;

/// <summary>The one place that decides the address, <c>rel</c> value and label of a link to a marketplace (decision MON-5).</summary>
public interface IOutboundMarketplaceLinkBuilder
{
    /// <summary>Builds the link. Synchronous and free of database access: it reads only bound options.</summary>
    OutboundMarketplaceLink Build(string marketplaceSlug, string? itemSlug, string? variantSlug, AffiliatePlacement placement);
}
