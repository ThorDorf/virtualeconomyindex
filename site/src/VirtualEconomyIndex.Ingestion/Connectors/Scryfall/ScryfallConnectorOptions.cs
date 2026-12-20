using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Connectors.Scryfall;

/// <summary>The keys of <c>Connectors:Scryfall</c> that only this connector reads (task EXP-042 step 6).</summary>
public sealed class ScryfallConnectorOptions
{
    public const string SectionName = "Connectors:Scryfall";

    /// <summary>Seconds before the step deadline at which a preparation call stops working.</summary>
    [Range(0, 60)]
    public int StepSafetySeconds { get; set; } = 5;

    /// <summary>Size of one <c>Range</c> request of the download, in kilobytes (32768, so 32 MB).</summary>
    [Range(1, 1048576)]
    public int DownloadChunkKilobytes { get; set; } = 32768;

    /// <summary>The longest line of the decompressed file; a longer one makes the file invalid.</summary>
    [Range(1, 65536)]
    public int MaximumLineKilobytes { get; set; } = 1024;

    /// <summary>The path of the bulk-data listing, relative to <c>BaseAddress</c>.</summary>
    [Required]
    public string BulkDataPath { get; set; } = "bulk-data";

    /// <summary>The <c>type</c> of the listing entry whose file is read.</summary>
    [Required]
    public string BulkDataType { get; set; } = "default_cards";

    /// <summary>The <c>Accept</c> header of the listing request (the terms record of EXP-041, point 8).</summary>
    [Required]
    public string ListingAcceptHeader { get; set; } = "application/json";

    /// <summary>The <c>Accept</c> header of the download requests: the media type the download host sends.</summary>
    [Required]
    public string DownloadAcceptHeader { get; set; } = "application/gzip";
}
