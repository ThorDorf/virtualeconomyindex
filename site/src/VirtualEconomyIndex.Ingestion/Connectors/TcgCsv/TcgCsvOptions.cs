using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;

/// <summary>The keys of <c>Connectors:&lt;ConnectorName&gt;</c> that only the connectors of TCGCSV read, bound under the connector name. The paths are relative to the base address.</summary>
public sealed class TcgCsvOptions
{
    /// <summary>The number of the card game at TCGplayer.</summary>
    [Range(1, int.MaxValue)]
    public int CategoryIdentifier { get; set; }

    /// <summary>The text file with the time of the newest build; the lists are read again only when it changes.</summary>
    [Required]
    public string LastUpdatedPath { get; set; } = string.Empty;

    /// <summary>The list of sets; <c>{0}</c> is the category.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*")]
    public string SetsPath { get; set; } = string.Empty;

    /// <summary>The products of a set; <c>{0}</c> is the category, <c>{1}</c> the set.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*\{1\}.*")]
    public string ProductsPath { get; set; } = string.Empty;

    /// <summary>The prices of a set; <c>{0}</c> is the category, <c>{1}</c> the set.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*\{1\}.*")]
    public string PricesPath { get; set; } = string.Empty;

    /// <summary>The page of a product, which every shown price links to; <c>{0}</c> is the product.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*")]
    public string ProductUrlTemplate { get; set; } = string.Empty;

    /// <summary>Sets that hold no ordinary cards, by the name the source gives them.</summary>
    [Required]
    public IReadOnlyList<string> ExcludedSets { get; set; } = [];

    /// <summary>Rarities that are not cards to collect, such as the code cards of the online game.</summary>
    [Required]
    public IReadOnlyList<string> ExcludedRarities { get; set; } = [];

    /// <summary>Whether sealed products, such as booster boxes, are read beside the cards.</summary>
    public bool IncludeSealedProducts { get; set; }

    /// <summary>Excluded sets whose sealed products are read all the same, by the name the source gives them.</summary>
    [Required]
    public IReadOnlyList<string> SealedProductSets { get; set; } = [];

    /// <summary>A product without a number whose name holds one of these is no sealed product, such as a code card.</summary>
    [Required]
    public IReadOnlyList<string> ExcludedSealedProductWords { get; set; } = [];

    /// <summary>Seconds before the step deadline at which the preparation stops starting new sets.</summary>
    [Range(1, 60)]
    public int StepSafetySeconds { get; set; } = 10;

    /// <summary>A set without a usable answer is tried in this many steps; then its former prices stay.</summary>
    [Range(1, 100)]
    public int MaximumAttemptsPerSet { get; set; } = 3;

    /// <summary>With more sets than this without a usable answer the whole reading fails, because the source has changed.</summary>
    [Range(0, 1000)]
    public int MaximumPassedSets { get; set; } = 10;

    /// <summary>When the newest build is older than this, polls fail, so old prices are not shown as current.</summary>
    [Range(1, 365)]
    public int MaximumBuildAgeDays { get; set; } = 3;

    /// <summary>
    /// A market price is left out when the cheapest offer is more than this many times higher: the price is then left over from an
    /// old or mistaken sale of a card that hardly ever sells, and nobody can buy near it.
    /// </summary>
    [Range(1.0, 1000.0)]
    public decimal MaximumOfferToMarketPriceRatio { get; set; } = 3m;
}
