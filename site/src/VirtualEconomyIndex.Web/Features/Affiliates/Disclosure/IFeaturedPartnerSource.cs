namespace VirtualEconomyIndex.Web.Features.Affiliates.Disclosure;

/// <summary>Reports whether a marketplace is a featured partner. Implemented by the featured-marketplace feature (MON-010).</summary>
public interface IFeaturedPartnerSource
{
    bool IsFeaturedPartner(string marketplaceSlug);
}
