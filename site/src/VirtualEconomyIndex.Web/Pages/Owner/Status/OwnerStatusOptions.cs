using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

/// <summary>
/// The <c>Owner</c> configuration section: the key that opens <c>/owner/status/</c> and the thresholds of architecture
/// section 9.7. The thresholds have their defaults in <c>Configuration/Web.OwnerStatus.json</c>; the key comes only from the
/// environment variable <c>Owner__Key</c> and is never in a committed file (<c>appsettings.Development.json</c> holds the
/// development value).
/// </summary>
public sealed class OwnerStatusOptions
{
    public const string SectionName = "Owner";

    /// <summary>The secret owner key. Without it the page answers 404.</summary>
    public string? Key { get; set; }

    [Required(AllowEmptyStrings = false)]
    public string CookieName { get; set; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    public string CookiePath { get; set; } = string.Empty;

    [Range(1, 365)]
    public int CookieLifetimeDays { get; set; }

    /// <summary>No <c>/jobs/run</c> call for this many <c>Jobs:CallIntervalSeconds</c> is a warning.</summary>
    [Range(1, 1000)]
    public int JobRunCallWarningIntervals { get; set; }

    /// <summary>No <c>/jobs/run</c> call for this many <c>Jobs:CallIntervalSeconds</c> is an error.</summary>
    [Range(1, 1000)]
    public int JobRunCallErrorIntervals { get; set; }

    [Range(1, 1000)]
    public int JobWarningConsecutiveFailures { get; set; }

    [Range(1, 1000)]
    public int JobErrorConsecutiveFailures { get; set; }

    [Range(1, 100000)]
    public int JobPendingWarningMinutes { get; set; }

    [Range(1, 100000)]
    public int ConnectorWarningIntervals { get; set; }

    [Range(1, 100000)]
    public int ConnectorErrorIntervals { get; set; }

    /// <summary>A summary seen within this many minutes counts as fresh.</summary>
    [Range(1, 100000)]
    public int FreshSummaryWindowMinutes { get; set; }

    /// <summary>A fresh share under this percentage is a warning.</summary>
    [Range(0, 100)]
    public int FreshShareWarningPercent { get; set; }

    /// <summary>A fresh share under this percentage is an error.</summary>
    [Range(0, 100)]
    public int FreshShareErrorPercent { get; set; }

    /// <summary>The size limit of the database plan, in bytes.</summary>
    [Range(1L, long.MaxValue)]
    public long DatabaseSizeLimitBytes { get; set; }

    [Range(1, 100)]
    public int DatabaseSizeWarningPercent { get; set; }

    [Range(1, 100)]
    public int DatabaseSizeErrorPercent { get; set; }

    [Range(1, 100000)]
    public int WorkingSetWarningMegabytes { get; set; }

    [Range(1, 100000)]
    public int WorkingSetErrorMegabytes { get; set; }

    /// <summary>How many of the latest warnings and errors are listed.</summary>
    [Range(1, 1000)]
    public int LogRowLimit { get; set; }

    /// <summary>How many days of page views are listed.</summary>
    [Range(1, 366)]
    public int PageViewDays { get; set; }

    /// <summary>Log messages and job error texts are cut to this many characters.</summary>
    [Range(1, 100000)]
    public int MessageMaximumLength { get; set; }

    /// <summary>Exception texts are cut to this many characters.</summary>
    [Range(1, 100000)]
    public int ExceptionTextMaximumLength { get; set; }

    public TimeSpan CookieLifetime => TimeSpan.FromDays(CookieLifetimeDays);
}
