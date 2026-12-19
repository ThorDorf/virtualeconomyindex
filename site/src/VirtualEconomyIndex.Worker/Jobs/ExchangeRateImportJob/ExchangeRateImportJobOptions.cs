using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.ExchangeRateImportJob;

/// <summary>The <c>ExchangeRates</c> configuration section, with its defaults in <c>Configuration/Worker.ExchangeRateImportJob.json</c>.</summary>
public sealed class ExchangeRateImportJobOptions
{
    public const string SectionName = "ExchangeRates";

    /// <summary>
    /// A run fails after writing when the newest stored rate date is more than this many days before today
    /// (architecture section 4.2); the stored rates stay in use.
    /// </summary>
    [Range(1, 365)]
    public int MaximumAgeDays { get; set; }
}
