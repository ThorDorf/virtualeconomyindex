using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Connectors.Universalis;

/// <summary>The section <c>Universalis</c>: what the connectors of all data centres and the readers of the item list and the sales share.</summary>
public sealed class UniversalisOptions
{
    public const string SectionName = "Universalis";

    /// <summary>The data centre each connector reads, by connector name.</summary>
    [Required]
    [MinLength(1)]
    public Dictionary<string, string> DataCentres { get; } = new(StringComparer.Ordinal);

    /// <summary>The identifiers of all items that can be sold on the market board.</summary>
    [Required]
    public string MarketableItemsPath { get; set; } = string.Empty;

    /// <summary>The current prices of several items; <c>{0}</c> is the data centre, <c>{1}</c> the identifiers.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*\{1\}.*")]
    public string PricesPath { get; set; } = string.Empty;

    /// <summary>The latest sales of several items; <c>{0}</c> is the data centre, <c>{1}</c> the identifiers.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*\{1\}.*")]
    public string LatestSalesPath { get; set; } = string.Empty;

    /// <summary>From this many of the latest sales on, their middle price is what players pay: a single sale can be an accident or a gift.</summary>
    [Range(1, 100)]
    public int MinimumLatestSales { get; set; }

    /// <summary>The past sales of several items; <c>{0}</c> is the data centre, <c>{1}</c> the identifiers, <c>{2}</c> the seconds to go back.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*\{1\}.*\{2\}.*")]
    public string SalesPath { get; set; } = string.Empty;

    /// <summary>The page of an item at the source; <c>{0}</c> is the item identifier.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*")]
    public string ItemUrlTemplate { get; set; } = string.Empty;

    /// <summary>Items per request. The source accepts at most 100.</summary>
    [Range(1, 100)]
    public int ItemsPerRequest { get; set; }

    /// <summary>Price requests at the same time. The source accepts at most 8 connections from one address.</summary>
    [Range(1, 8)]
    public int ParallelRequests { get; set; }

    /// <summary>The code of the game currency (<c>currencies.code</c>) the prices are in.</summary>
    [Required]
    [RegularExpression("[A-Z]{3,10}")]
    public string CurrencyCode { get; set; } = string.Empty;

    /// <summary>Players upload the prices. One uploaded longer ago than this many hours is not a current price (decision PROD-5).</summary>
    [Range(1, 8760)]
    public int MaximumPriceAgeHours { get; set; }

    /// <summary>
    /// An offer from this price on, in gil, must be backed by sales. Players ask 999,999,999 gil for things nobody buys, to show them or as a joke.
    /// </summary>
    [Range(typeof(decimal), "1", "1000000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal HighOfferMinimumPrice { get; set; }

    /// <summary>A high offer above this many times what players paid, or without any known sale, is no price.</summary>
    [Range(1, 1000)]
    public int HighOfferMaximumTimesSalePrice { get; set; }

    /// <summary>
    /// An offer below this share of what players paid, in percent, is no price: one thing put up for 1 gil by mistake is gone at once,
    /// but stays in the last upload.
    /// </summary>
    [Range(0, 100)]
    public int LowOfferMinimumPercentOfSalePrice { get; set; }

    /// <summary>How long an item list is reused, because an import of several steps asks for it in each step.</summary>
    [Range(0, 24)]
    public int ItemListLifetimeHours { get; set; }
}
