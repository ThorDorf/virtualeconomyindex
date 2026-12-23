using VirtualEconomyIndex.Web.Features.Affiliates.Disclosure;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Featured;

/// <summary>Tells the disclosure page which marketplaces are featured today.</summary>
internal sealed class FeaturedPartnerSource(FeaturedPartnerSelector selector) : IFeaturedPartnerSource
{
    public bool IsFeaturedPartner(string marketplaceSlug)
    {
        return selector.GetActivePartners().Any(partner => string.Equals(partner.MarketplaceSlug, marketplaceSlug, StringComparison.Ordinal));
    }
}
