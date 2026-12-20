using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.ExchangeRateHistoryImportJob;

/// <summary>The <c>ExchangeRateHistory</c> configuration section, with its defaults in <c>Configuration/Worker.ExchangeRateHistoryImportJob.json</c>.</summary>
public sealed class ExchangeRateHistoryImportJobOptions
{
    public const string SectionName = "ExchangeRateHistory";

    /// <summary>
    /// The most rows one multi-row upsert writes (decision TECH-3). Whole dates go into one statement, so a statement holds
    /// fewer rows when the next date would not fit.
    /// </summary>
    [Range(1, 1000)]
    public int BatchRowCount { get; set; }
}
