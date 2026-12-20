using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Seo.CrawlerHits;

/// <summary>
/// The <c>CrawlerLogs:Recorder</c> configuration section (architecture section 8), with its values in
/// <c>Configuration/Web.SeoCrawlerHits.json</c>.
/// </summary>
public sealed class CrawlerHitRecorderOptions
{
    public const string SectionName = "CrawlerLogs:Recorder";

    /// <summary>When false, nothing of the recorder is registered.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Seconds after the last flush before the next crawler request starts a flush.</summary>
    [Range(1, int.MaxValue)]
    public int FlushIntervalSeconds { get; set; } = 60;

    /// <summary>The longest wait for the last flush when the application stops.</summary>
    [Range(1, int.MaxValue)]
    public int ShutdownFlushSeconds { get; set; } = 5;

    /// <summary>The most entries held in memory between two flushes; further entries are dropped and counted.</summary>
    [Range(1, int.MaxValue)]
    public int QueueCapacity { get; set; } = 10000;

    /// <summary>The most distinct paths whose page type one flush looks up; further paths are <c>Other</c>.</summary>
    [Range(1, int.MaxValue)]
    public int MaximumPathsPerFlush { get; set; } = 5000;

    /// <summary>How long a verification result is kept.</summary>
    [Range(1, int.MaxValue)]
    public int VerificationCacheMinutes { get; set; } = 1440;

    /// <summary>The most crawler and address pairs whose result is kept; the oldest is evicted.</summary>
    [Range(1, int.MaxValue)]
    public int MaximumCachedAddresses { get; set; } = 10000;

    /// <summary>The shortest time between two downloads of one address-range list.</summary>
    [Range(1, int.MaxValue)]
    public int AddressRangesRefreshHours { get; set; } = 24;

    /// <summary>The timeout of one address-range download.</summary>
    [Range(1, int.MaxValue)]
    public int AddressRangesDownloadTimeoutSeconds { get; set; } = 30;

    /// <summary>The timeout of one reverse or forward name lookup.</summary>
    [Range(1, int.MaxValue)]
    public int DnsTimeoutSeconds { get; set; } = 5;
}
