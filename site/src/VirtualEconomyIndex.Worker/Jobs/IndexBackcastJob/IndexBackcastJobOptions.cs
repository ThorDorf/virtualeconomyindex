using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.IndexBackcastJob;

/// <summary>The <c>IndexBackcast</c> configuration section, with its defaults in <c>Configuration/Worker.IndexBackcastJob.json</c>.</summary>
public sealed class IndexBackcastJobOptions
{
    public const string SectionName = "IndexBackcast";

    /// <summary>The oldest day written is this many days before today.</summary>
    [Range(1, 36500)]
    public int MaximumDays { get; set; }

    /// <summary>Days calculated and written together; the deadline of the step is checked between batches.</summary>
    [Range(1, 1000)]
    public int DaysPerBatch { get; set; }
}
