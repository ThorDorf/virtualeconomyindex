using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Api.Endpoints.PriceFiles;

/// <summary>The <c>Api:PriceFile</c> configuration section: every current price of a game in one file, made in advance.</summary>
public sealed class PriceFileOptions
{
    public const string SectionName = "Api:PriceFile";

    /// <summary>Where the files lie. A relative path is relative to the content root.</summary>
    [Required]
    public string Directory { get; set; } = string.Empty;

    [Range(1, 50000)]
    public int PricesPerStatement { get; set; }

    /// <summary>An older file is not handed out: its prices are no longer current.</summary>
    [Range(1, 168)]
    public int MaximumAgeHours { get; set; }
}
