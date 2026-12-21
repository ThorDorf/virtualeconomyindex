using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.SourceHistoryImportJob;

/// <summary>The <c>SourceHistoryImport</c> configuration section, with its defaults in <c>Configuration/Worker.SourceHistoryImportJob.json</c>.</summary>
public sealed class SourceHistoryImportJobOptions
{
    public const string SectionName = "SourceHistoryImport";

    /// <summary>The game whose variants are imported (<c>games.slug</c>). Every registered history client serves this game.</summary>
    [Required]
    public string GameSlug { get; set; } = string.Empty;

    /// <summary>Hours between two imports of a source's window statistics.</summary>
    [Range(1, 720)]
    public int StatisticsRefreshHours { get; set; }

    /// <summary>A daily series imported less than this many days ago is not requested again.</summary>
    [Range(1, 365)]
    public int SeriesRefreshDays { get; set; }

    /// <summary>The most series one step requests, over all sources.</summary>
    [Range(1, 1000)]
    public int VariantsPerStep { get; set; }
}
