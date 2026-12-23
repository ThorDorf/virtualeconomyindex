using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob.Evidence;

/// <summary>One sale of a rare item, with where and when it was seen.</summary>
public sealed class KnownSaleOptions
{
    /// <summary>The price it sold for, in the currency of the game's prices.</summary>
    [Range(typeof(decimal), "0", "1000000000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal Price { get; set; }

    public DateOnly Date { get; set; }

    [Required]
    public string Source { get; set; } = string.Empty;
}
