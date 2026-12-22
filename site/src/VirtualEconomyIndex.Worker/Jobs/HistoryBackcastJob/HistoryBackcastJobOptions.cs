using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;

/// <summary>The <c>HistoryBackcast</c> configuration section, with its defaults in <c>Configuration/Worker.HistoryBackcastJob.json</c>.</summary>
public sealed class HistoryBackcastJobOptions
{
    public const string SectionName = "HistoryBackcast";

    /// <summary>The sources whose daily series are used (<c>source_price_daily.source_name</c>), best first.</summary>
    [Required]
    [MinLength(1)]
    public IList<string> SourcePriority { get; } = [];

    /// <summary>The oldest day written is this many days before today.</summary>
    [Range(1, 36500)]
    public int MaximumDays { get; set; }

    /// <summary>
    /// A price converts at the rate of its own day or the most recent earlier one (weekends, bank holidays), but never at a rate more
    /// than this many days older: a longer gap means that the rates are not imported yet.
    /// </summary>
    [Range(0, 366)]
    public int MaximumRateAgeDays { get; set; }

    /// <summary>The source price that is compared with our first own close may be this many days away from it.</summary>
    [Range(0, 60)]
    public int MaximumAnchorDistanceDays { get; set; }

    /// <summary>A source whose price is more than this many times above or below our first own close is not used for the variant.</summary>
    [Range(1.0, 1000.0)]
    public decimal MaximumScaleFactor { get; set; }

    /// <summary>Variants read and written together; the deadline of the step is checked between batches.</summary>
    [Range(1, 1000)]
    public int VariantsPerBatch { get; set; }

    /// <summary>The most rows one multi-row upsert writes (decision TECH-3).</summary>
    [Range(1, 1000)]
    public int WriteBatchSize { get; set; }
}
