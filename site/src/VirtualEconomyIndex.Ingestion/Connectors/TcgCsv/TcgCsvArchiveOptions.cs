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
}
