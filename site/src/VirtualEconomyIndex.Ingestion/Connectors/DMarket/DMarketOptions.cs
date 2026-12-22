using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Connectors.DMarket;

/// <summary>The keys of <c>Connectors:DMarket</c> that only this connector reads.</summary>
public sealed class DMarketOptions
{
    public const string SectionName = "Connectors:DMarket";

    /// <summary>How many price units make one dollar: DMarket documents amounts in cents, so 100.</summary>
    [Range(1, 100000)]
    public int PriceDivisor { get; set; }

    /// <summary>The most titles one request asks for.</summary>
    [Range(1, 1000)]
    public int BatchSize { get; set; }

    /// <summary>The most requests of one step; the rest of the step's time is for writing what they returned.</summary>
    [Range(1, 1000)]
    public int MaximumBatchesPerStep { get; set; }

    /// <summary>DMarket's identifier of the game; <c>a8db</c> is Counter-Strike 2.</summary>
    [Required]
    public string GameIdentifier { get; set; } = string.Empty;

    /// <summary>The public page of an item; <c>{title}</c> is replaced by its escaped name. It has a query string, because the affiliate template appends to it.</summary>
    [Required]
    public string ListingUrlTemplate { get; set; } = string.Empty;
}
