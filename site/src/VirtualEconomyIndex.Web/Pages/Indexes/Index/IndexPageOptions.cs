using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Indexes.Index;

/// <summary>The <c>Pages:Indexes</c> configuration section (task WEB-040).</summary>
public sealed class IndexPageOptions
{
    public const string SectionName = "Pages:Indexes";

    /// <summary>The index whose value is a market value in dollars, not points.</summary>
    [Required]
    public string MarketCapitalisationIndexSlug { get; set; } = "cs2-market-capitalisation";

    /// <summary>
    /// The address the version segment of the data interface follows. Decision HOST-4 allows no <c>api</c> subdomain, so it
    /// is a folder of the main host.
    /// </summary>
    [Required]
    [Url]
    public string ApiOrigin { get; set; } = "https://virtualeconomyindex.com/api";

    /// <summary>The methodology page of the change tiles.</summary>
    [Required]
    public string PriceChangeMethodologyPath { get; set; } = "/methodology/price-change/";

    /// <summary>The methodology page of the all-time high and low tiles.</summary>
    [Required]
    public string AllTimeMethodologyPath { get; set; } = "/methodology/all-time-high-and-low/";

    /// <summary>The methodology page of an index that has no page of its own.</summary>
    [Required]
    public string IndexMethodologyPath { get; set; } = "/methodology/index-rules/";
}
