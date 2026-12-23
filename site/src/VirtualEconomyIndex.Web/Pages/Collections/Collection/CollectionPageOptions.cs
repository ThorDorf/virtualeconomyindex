using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Collections.Collection;

/// <summary>The <c>CollectionPage</c> configuration section (task WEB-031).</summary>
public sealed class CollectionPageOptions
{
    public const string SectionName = "CollectionPage";

    /// <summary>The tool slug of the trade-up calculator; it is linked only when the tool catalogue has it.</summary>
    [Required]
    public string TradeUpToolSlug { get; set; } = "trade-up-calculator";

    /// <summary>The methodology page of the reference price.</summary>
    [Required]
    public string ReferencePriceMethodologyPath { get; set; } = "/methodology/reference-price/";

    /// <summary>The methodology page of the price change.</summary>
    [Required]
    public string PriceChangeMethodologyPath { get; set; } = "/methodology/price-change/";

    /// <summary>The most items named in the structured data list.</summary>
    [Range(1, 1000)]
    public int MaximumStructuredDataItems { get; set; } = 100;

    /// <summary>The items of one rarity that are shown at once; the others open on request.</summary>
    [Range(1, 1000)]
    public int ItemsShownPerRarity { get; set; } = 9;

    /// <summary>The newest cases among which the cases of the collection are looked up for their picture and price.</summary>
    [Range(1, 500)]
    public int CaseCandidates { get; set; } = 100;

    /// <summary>The rarity keys no trade-up leads to or from.</summary>
    public IReadOnlyList<string> RaritiesWithoutTradeUp { get; set; } = ["rarity_contraband_weapon"];

    /// <summary>The group summary is omitted with fewer sentences than this (playbook section 3.4).</summary>
    [Range(1, 10)]
    public int MinimumSummarySentences { get; set; } = 2;

    /// <summary>The most sentences of the group summary.</summary>
    [Range(1, 10)]
    public int MaximumSummarySentences { get; set; } = 4;
}
