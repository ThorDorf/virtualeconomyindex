using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Items.Item;

/// <summary>The <c>ItemPage</c> configuration section (task WEB-020).</summary>
public sealed class ItemPageOptions
{
    public const string SectionName = "ItemPage";

    /// <summary>A reference price resting on at most this many marketplaces carries the "Low confidence" badge.</summary>
    [Range(0, 100)]
    public int LowConfidenceMaximumMarketplaces { get; set; } = 2;

    /// <summary>The page says how far the cheapest offer lies below the typical price from this many percent on.</summary>
    [Range(1, 100)]
    public int MinimumSavingPercent { get; set; } = 5;

    /// <summary>The categories whose items carry their own name before the bar and their group after it, such as "Sir Bloody Miami Darryl | The Professionals".</summary>
    public IList<string> NameFirstCategories { get; } = ["Agents"];

    /// <summary>The games with one price source, which is not a shop: their pages have no marketplace comparison table.</summary>
    [Required]
    public IReadOnlyList<string> GamesWithOnePriceSource { get; set; } = ["mtg", "pokemon", "yu-gi-oh"];

    /// <summary>The games whose items trade unranked and at their highest rank, so that item pages and lists tell both prices.</summary>
    [Required]
    public IReadOnlyList<string> GamesWithRanks { get; set; } = ["warframe"];

    /// <summary>The methodology page of the price after fees, linked under the comparison table.</summary>
    [Required]
    public string AfterFeesMethodologyPath { get; set; } = "/methodology/marketplace-fees/";

    /// <summary>The width of the image named in the <c>Product</c> node; one of the configured image sizes.</summary>
    [Range(1, 4096)]
    public int ProductImageWidthPixels { get; set; } = 512;

    /// <summary>The background colour (hue step 0 to 11) by game slug, for games whose items have no pictures to take one from.</summary>
    public Dictionary<string, int> GameTints { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// Where the prices come from, by game slug, for games with one source. The texts <c>PriceBasis.&lt;slug&gt;</c>,
    /// <c>PriceSourceLead.&lt;slug&gt;</c> and <c>PriceSourceName.&lt;slug&gt;</c> go with it.
    /// </summary>
    public Dictionary<string, string> PriceSourceUrls { get; } = new(StringComparer.Ordinal);

    /// <summary>The first day of the current season, by game slug, for games whose economy starts again every season; the text is <c>SeasonDay.&lt;slug&gt;</c>.</summary>
    public Dictionary<string, DateOnly> SeasonStarts { get; } = new(StringComparer.Ordinal);

    /// <summary>An item has a similar price when it costs at most this many times as much, and at least that part; only for games with their own currency.</summary>
    [Range(1.0, 100.0)]
    public decimal SimilarPriceMaximumRatio { get; set; } = 2m;

    /// <summary>The slugs of the games whose related items with a similar name stand before those of the same category, because their categories are wide and their names tell the set, the card or the hero.</summary>
    public IReadOnlyList<string> GamesWithSimilarNamesFirst { get; set; } = [];
}
