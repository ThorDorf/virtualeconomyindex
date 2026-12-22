using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;

/// <summary>The <c>MarketplaceProfilePage</c> configuration section (task WEB-036).</summary>
public sealed class MarketplaceProfileOptions
{
    public const string SectionName = "MarketplaceProfilePage";

    /// <summary>The methodology page of the marketplace fees, linked under the fee table.</summary>
    [Required]
    public string FeeMethodologyPath { get; set; } = "/methodology/marketplace-fees/";
}
