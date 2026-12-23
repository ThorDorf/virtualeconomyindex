namespace VirtualEconomyIndex.Web.Features.Affiliates.Featured;

/// <summary>One featured partner. Both dates are included and are days in Coordinated Universal Time.</summary>
public sealed class FeaturedPartnerOptions
{
    /// <summary>The <c>Slug</c> of a configured <c>Marketplaces</c> entry.</summary>
    public string MarketplaceSlug { get; set; } = string.Empty;

    /// <summary>The key of the line of copy in <c>Resources/Features/Affiliates/Featured/FeaturedMarketplace.resx</c>.</summary>
    public string CopyResourceKey { get; set; } = string.Empty;

    /// <summary>For the partner's own marketplace profile page (plan section 5.4); the featured module does not show it.</summary>
    public string DiscountCode { get; set; } = string.Empty;

    public DateOnly StartsOn { get; set; }

    public DateOnly EndsOn { get; set; }
}
