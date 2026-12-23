using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.CollectedHistoryLoadJob;

/// <summary>The <c>CollectedHistory</c> configuration section, with its defaults in <c>Configuration/Worker.CollectedHistoryLoadJob.json</c>.</summary>
public sealed class CollectedHistoryLoadJobOptions
{
    public const string SectionName = "CollectedHistory";

    /// <summary>The folder with the files, from the content root. It lies under <c>App_Data</c>, which the web server never serves.</summary>
    [Required]
    public string Directory { get; set; } = string.Empty;

    /// <summary>Items read and written together; the deadline of the step is checked between batches.</summary>
    [Range(1, 500)]
    public int ItemsPerBatch { get; set; }

    /// <summary>A file is done when at least this share of its items is in the catalogue. Below it, the catalogue is still being imported.</summary>
    [Range(1, 100)]
    public int MinimumMatchedPercent { get; set; }

    /// <summary>Series whose missing graph is drawn together; the deadline of the step is checked between batches.</summary>
    [Range(1, 500)]
    public int GraphsPerBatch { get; set; }

    /// <summary>The wait before a file whose items are not in the catalogue yet is read again.</summary>
    [Range(1, 1440)]
    public int RetryMinutes { get; set; }

    /// <summary>After this many readings that found some items a file is done, whatever share it was.</summary>
    [Range(1, 1000)]
    public int MaximumAttempts { get; set; }
}
