using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.DailySeriesImport;

/// <summary>How the published daily series of one exchange is imported; every import binds its own section, <c>DailySeriesImport:&lt;name&gt;</c>.</summary>
public sealed class DailySeriesImportOptions
{
    /// <summary><c>marketplaces.slug</c> of the exchange whose item identifiers the source takes.</summary>
    [Required]
    public string MarketplaceSlug { get; set; } = string.Empty;

    /// <summary><c>source_price_daily.source_name</c> of the first import of an item, which <c>HistoryBackcast:SourcePriority</c> names.</summary>
    [Required]
    [StringLength(32)]
    public string SourceName { get; set; } = string.Empty;

    /// <summary>
    /// The source name of the days that come after it. The backcast does not read them, because the daily closes of the site come
    /// from its own prices; the rule of an index names both sources for the traded value.
    /// </summary>
    [Required]
    [StringLength(32)]
    public string LaterDaysSourceName { get; set; } = string.Empty;

    /// <summary>Days of history kept at the first import.</summary>
    [Range(1, 3650)]
    public int MaximumDays { get; set; }

    /// <summary>Days looked back at for an item that already has history. Without the limit, one that is rarely traded makes the source send months for its whole request.</summary>
    [Range(1, 3650)]
    public int MaximumLaterDays { get; set; } = 14;

    /// <summary>Days asked for again although they are stored, for a source that hears of some trades days later. 0 for one whose days are final.</summary>
    [Range(0, 60)]
    public int RereadDays { get; set; }

    /// <summary>Identifiers at the exchange of the best-known items, which a run reads first. The first import of a whole game takes hours.</summary>
    public IReadOnlyList<string> FirstItemIdentifiers { get; set; } = [];

    [Range(1, 200)]
    public int ItemsPerRequest { get; set; }

    /// <summary>A step starts no new request after this many seconds, so that other jobs of the call get their turn.</summary>
    [Range(1, 200)]
    public int SecondsPerStep { get; set; }
}
