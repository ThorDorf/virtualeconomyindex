using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.Notifications.NotificationDispatchJob;

/// <summary>The <c>Notifications:Dispatch</c> configuration section.</summary>
public sealed class NotificationDispatchJobOptions
{
    public const string SectionName = "Notifications:Dispatch";

    [Range(1, 1000)]
    public int BatchSize { get; set; }

    /// <summary>The wait after the first, second and later failed attempts; the last value repeats.</summary>
    [Required]
    [MinLength(1)]
    public List<int> BackoffSeconds { get; set; } = [];

    [Range(1, 20)]
    public int MaximumAttempts { get; set; }

    /// <summary>A message claimed longer ago than this was lost in a recycle and is sent again.</summary>
    [Range(1, 1440)]
    public int StuckSendingMinutes { get; set; }

    /// <summary>The wait while the provider refuses our account, or the quota is used up.</summary>
    [Range(60, 86400)]
    public int ProviderPauseSeconds { get; set; }

    /// <summary>The same for a sign-in link: short, because the link expires while it waits.</summary>
    [Range(1, 900)]
    public int SignInLinkPauseSeconds { get; set; }

    /// <summary>
    /// Alert and weekly emails a day for all accounts together. Kept below the daily quota of the provider, so that sign-in links always get
    /// through; the rest of the alerts goes out the next day.
    /// </summary>
    [Range(1, 1000000)]
    public int MaximumAlertsPerDay { get; set; }

    /// <summary>The weekly email stops at this many alert and weekly emails a day, so that alerts still fit after it, and goes on the next day.</summary>
    [Range(1, 1000000)]
    public int MaximumWeeklyEmailsPerDay { get; set; }

    /// <summary>Alert messages a day for one account.</summary>
    [Range(1, 10000)]
    public int MaximumAlertsPerUserPerDay { get; set; }

    /// <summary>Messages in a row that an address refuses before it is switched off.</summary>
    [Range(1, 100)]
    public int ChannelFailureLimit { get; set; }
}
