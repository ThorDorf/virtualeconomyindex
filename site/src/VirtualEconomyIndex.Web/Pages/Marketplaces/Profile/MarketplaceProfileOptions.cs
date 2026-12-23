using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;

/// <summary>The <c>MarketplaceProfilePage</c> configuration section (task WEB-036).</summary>
public sealed class MarketplaceProfileOptions
{
    public const string SectionName = "MarketplaceProfilePage";

    /// <summary>The methodology page of the marketplace fees, linked under the fee table.</summary>
    [Required]
    public string FeeMethodologyPath { get; set; } = "/methodology/marketplace-fees/";

    /// <summary>The background hue of a marketplace, 0 to 11 (<c>ItemTintColour</c>), by slug; one without a hue is neutral.</summary>
    public Dictionary<string, int> StageHues { get; set; } = [];

    /// <summary>How many of the cheapest items the profile shows.</summary>
    [Range(1, 20)]
    public int CheapestItemCount { get; set; } = 12;

    /// <summary>How many pairs of marketplaces the list offers to compare.</summary>
    [Range(1, 45)]
    public int ComparisonLinkCount { get; set; } = 10;

    /// <summary>How many other comparisons a comparison links to. With the list and the two profiles this gives each pair its inbound links.</summary>
    [Range(1, 20)]
    public int OtherComparisonLinkCount { get; set; } = 6;

    /// <summary>How many of the largest price gaps the comparison shows as cards; the rest is a folded table.</summary>
    [Range(1, 24)]
    public int GapCardCount { get; set; } = 12;

    /// <summary>The price of the example sale that shows what a seller keeps.</summary>
    [Range(100, 1_000_000)]
    public int SaleExamplePriceCents { get; set; } = 10_000;

    public int? StageHue(string marketplaceSlug) => StageHues.TryGetValue(marketplaceSlug, out var hue) ? hue : null;
}
