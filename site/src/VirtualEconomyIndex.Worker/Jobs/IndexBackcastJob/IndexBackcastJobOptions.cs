using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.IndexBackcastJob;

/// <summary>The <c>IndexBackcast</c> configuration section, with its defaults in <c>Configuration/Worker.IndexBackcastJob.json</c>.</summary>
public sealed class IndexBackcastJobOptions
{
    public const string SectionName = "IndexBackcast";

    /// <summary>The oldest day written is this many days before today.</summary>
    [Range(1, 36500)]
    public int MaximumDays { get; set; }

    /// <summary>For this many days after its constitution the past of an index is written again by every run, because the price history it rests on is still being imported and scaled.</summary>
    [Range(0, 60)]
    public int SettlingDays { get; set; }

    /// <summary>Days calculated and written together; the deadline of the step is checked between batches.</summary>
    [Range(1, 1000)]
    public int DaysPerBatch { get; set; }
}
