using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;

/// <summary>The settings of the archive of daily prices, which holds every card game, from the section <c>TcgCsvArchive</c>.</summary>
public sealed class TcgCsvArchiveOptions
{
    public const string SectionName = "TcgCsvArchive";

    [Required]
    [Url]
    public string BaseAddress { get; set; } = string.Empty;

    /// <summary>The prices of every set on one day; <c>{0}</c> is the date.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*")]
    public string Path { get; set; } = string.Empty;

    /// <summary>A daily archive larger than this is refused.</summary>
    [Range(1, 200)]
    public int MaximumMegabytes { get; set; }

    /// <summary>The order of the PPMd model the source packs its archive with.</summary>
    [Range(2, 32)]
    public int ModelOrder { get; set; } = 8;

    /// <summary>The memory of that model, which reading a day needs as well.</summary>
    [Range(1, 256)]
    public int ModelMegabytes { get; set; } = 16;

    /// <summary>
    /// A market price is left out when the cheapest offer is more than this many times higher: the price is then left over from an
    /// old or mistaken sale of a card that hardly ever sells, and nobody can buy near it.
    /// </summary>
    [Range(1.0, 1000.0)]
    public decimal MaximumOfferToMarketPriceRatio { get; set; } = 3m;
}
