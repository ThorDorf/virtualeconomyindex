using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;

/// <summary>The keys of <c>Connectors:TcgCsv</c> that only this connector reads. The paths are relative to the base address.</summary>
public sealed class TcgCsvOptions
{
    public const string SectionName = "Connectors:TcgCsv";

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

    /// <summary>The prices of every set on one day; <c>{0}</c> is the date.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*")]
    public string ArchivePath { get; set; } = string.Empty;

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

    /// <summary>Seconds before the step deadline at which the preparation stops starting new sets.</summary>
    [Range(1, 60)]
    public int StepSafetySeconds { get; set; } = 10;

    /// <summary>A daily archive larger than this is refused.</summary>
    [Range(1, 200)]
    public int MaximumArchiveMegabytes { get; set; } = 30;
}
