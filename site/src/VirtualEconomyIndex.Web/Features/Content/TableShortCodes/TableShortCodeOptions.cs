using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary>The <c>Content:TableShortCodes</c> configuration section (fragment <c>Configuration/Web.ContentTableShortCodes.json</c>).</summary>
public sealed class TableShortCodeOptions
{
    public const string SectionName = "Content:TableShortCodes";

    /// <summary>The game used when the page the table is shown on is not a game page.</summary>
    [Required]
    [MinLength(1)]
    public string GameSlug { get; set; } = "cs2";

    /// <summary>The largest number of rows of any table.</summary>
    [Range(1, 500)]
    public int MaximumRowCount { get; set; } = 50;

    /// <summary>How many days older than the newest case valuation a valuation may be and still be listed.</summary>
    [Range(0, 30)]
    public int MaximumCaseValuationLagDays { get; set; } = 1;

    /// <summary>The page that explains the price after fees.</summary>
    [Required]
    [MinLength(1)]
    public string FeesMethodologyPath { get; set; } = "/methodology/marketplace-fees/";

    /// <summary>What the data sources table says about each marketplace, by connector name.</summary>
    public Dictionary<string, DataSourceDescription> DataSources { get; set; } = new(StringComparer.Ordinal);
}
