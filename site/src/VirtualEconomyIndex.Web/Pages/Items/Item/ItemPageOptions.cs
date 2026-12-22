using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Items.Item;

/// <summary>The <c>ItemPage</c> configuration section (task WEB-020).</summary>
public sealed class ItemPageOptions
{
    public const string SectionName = "ItemPage";

    /// <summary>A reference price resting on at most this many marketplaces carries the "Low confidence" badge.</summary>
    [Range(0, 100)]
    public int LowConfidenceMaximumMarketplaces { get; set; } = 2;

    /// <summary>The categories whose items carry their own name before the bar and their group after it, such as "Sir Bloody Miami Darryl | The Professionals".</summary>
    public IList<string> NameFirstCategories { get; } = ["Agents"];

    /// <summary>The games with one price source, which is not a shop: their pages have no marketplace comparison table.</summary>
    [Required]
    public IReadOnlyList<string> GamesWithOnePriceSource { get; set; } = ["mtg"];

    /// <summary>The methodology page of the price after fees, linked under the comparison table.</summary>
    [Required]
    public string AfterFeesMethodologyPath { get; set; } = "/methodology/marketplace-fees/";

    /// <summary>The width of the image named in the <c>Product</c> node; one of the configured image sizes.</summary>
    [Range(1, 4096)]
    public int ProductImageWidthPixels { get; set; } = 512;

    /// <summary>The history length named in the description pattern, matching the default chart range.</summary>
    [Required]
    public string DescriptionHistoryLength { get; set; } = "90 days";
}
