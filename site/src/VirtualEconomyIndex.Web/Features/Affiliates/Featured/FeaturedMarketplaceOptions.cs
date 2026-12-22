namespace VirtualEconomyIndex.Web.Features.Affiliates.Featured;

/// <summary>The section <c>Affiliates:Featured</c>, with its defaults in <c>Configuration/Web.AffiliateFeatured.json</c>.</summary>
public sealed class FeaturedMarketplaceOptions
{
    public const string SectionName = "Affiliates:Featured";

    /// <summary>Plan section 5.4: at most three featured partners at a time.</summary>
    public const int MaximumPartners = 3;

    public bool Enabled { get; set; }

    public List<FeaturedPartnerOptions> Partners { get; } = [];
}
