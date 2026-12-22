using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Connectors.CsFloat;

/// <summary>The keys of <c>Connectors:CsFloat</c> that only this connector reads.</summary>
public sealed class CsFloatOptions
{
    public const string SectionName = "Connectors:CsFloat";

    /// <summary>How many price units make one dollar. CSFloat gives whole United States cents, so 100.</summary>
    [Range(1, 100000)]
    public int PriceDivisor { get; set; } = 100;
}
