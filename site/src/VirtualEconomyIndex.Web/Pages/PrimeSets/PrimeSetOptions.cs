using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.PrimeSets;

/// <summary>The settings of <c>/warframe/when-to-sell-a-prime-set/</c>.</summary>
public sealed class PrimeSetOptions
{
    public const string SectionName = "PrimeSets";

    /// <summary>How many days of history the page shows. Sets vaulted earlier are left out. 365 is the free year of every other page.</summary>
    [Range(100, 36500)]
    public int HistoryDays { get; set; }

    /// <summary>The set whose picture opens the page.</summary>
    [Required]
    public string OpeningSet { get; set; } = string.Empty;

    /// <summary>The start of a picture address.</summary>
    [Required]
    public string PictureAddress { get; set; } = string.Empty;

    /// <summary>The list of prime sets, which links to the page.</summary>
    [Required]
    public string ListPath { get; set; } = string.Empty;
}
