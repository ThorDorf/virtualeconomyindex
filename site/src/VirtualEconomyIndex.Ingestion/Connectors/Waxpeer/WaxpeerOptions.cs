using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Connectors.Waxpeer;

/// <summary>The keys of <c>Connectors:Waxpeer</c> that only this connector reads.</summary>
public sealed class WaxpeerOptions
{
    public const string SectionName = "Connectors:Waxpeer";

    /// <summary>
    /// How many price units make one dollar. Waxpeer documents integers in thousandths of a dollar, so 1000
    /// (1000 = 1 dollar); the value 1 would mean the prices are already dollars.
    /// </summary>
    [Range(1, 100000)]
    public int PriceDivisor { get; set; } = 1000;

    /// <summary>The value of the <c>game</c> query parameter that selects Counter-Strike.</summary>
    [Required]
    public string GameParameter { get; set; } = "csgo";
}
