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

    /// <summary>The background hue of an index, 0 to 11 (<c>ItemTintColour</c>), by slug.</summary>
    public Dictionary<string, int> StageHues { get; set; } = [];

    /// <summary>The hue of an index without a hue of its own.</summary>
    [Range(0, 11)]
    public int DefaultStageHue { get; set; } = 8;

    /// <summary>How many items "What is in it" shows as cards, and how many pictures stand on the ground of the page.</summary>
    [Range(1, 24)]
    public int CardCount { get; set; } = 12;

    /// <summary>How many pictures a panel of the list shows.</summary>
    [Range(1, 6)]
    public int PanelPictureCount { get; set; } = 3;

    /// <summary>How many other indexes an index page ends with.</summary>
    [Range(0, 12)]
    public int OtherIndexCount { get; set; } = 6;

    /// <summary>The set that stands for its game on the front page and at the top of the page of the game: one per game.</summary>
    public List<string> LeadingSlugs { get; set; } = [];

    /// <summary>The index whose items an index without items of its own shows, by slug.</summary>
    public Dictionary<string, string> BorrowedPictures { get; set; } = [];

    /// <summary>How many constituents stand open; the rest is folded.</summary>
    [Range(1, 100)]
    public int OpenConstituentCount { get; set; } = 10;
}
