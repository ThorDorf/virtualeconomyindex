using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Worker.Jobs.GameUpdateMonitorJob;

/// <summary>The settings of the section <c>GameUpdates</c> that the job reads; <c>Sources</c> belongs to the feed reader.</summary>
public sealed class GameUpdateMonitorJobOptions
{
    public const string SectionName = "GameUpdates";

    /// <summary>The configuration key of the owner's chat, which receives the notifications; empty sends none.</summary>
    public const string OwnerRecipientKey = "Distribution:ControlBot:OwnerChatIdentifier";

    /// <summary>The index whose value before and after an update is shown.</summary>
    [Required(AllowEmptyStrings = false)]
    public string HeadlineIndexSlug { get; set; } = "cs2-100";

    /// <summary>After this many failed runs in a row a failure is logged as an error instead of a warning.</summary>
    [Range(1, 1000)]
    public int ConsecutiveFailureErrorCount { get; set; } = 12;

    /// <summary>A new item has its first price when this many marketplaces list it.</summary>
    [Range(1, 100)]
    public int FirstPriceMinimumMarketplaces { get; set; } = 2;

    /// <summary>Updates this recent get the index value before them, also when it is calculated later.</summary>
    [Range(1, 365)]
    public int IndexValueDays { get; set; } = 60;

    [ValidateObjectMembers]
    public EventModeOptions EventMode { get; set; } = new();

    [ValidateObjectMembers]
    public OwnerNotificationOptions OwnerNotification { get; set; } = new();
}

/// <summary>When the hours after an update or a sharp index move get extra attention.</summary>
public sealed class EventModeOptions
{
    /// <summary>An index that moved more than this within <see cref="WindowHours"/> starts event mode.</summary>
    [Range(1, 100)]
    public int IndexMovePercent { get; set; } = 4;

    [Range(1, 168)]
    public int WindowHours { get; set; } = 6;

    /// <summary>How long event mode lasts.</summary>
    [Range(1, 720)]
    public int DurationHours { get; set; } = 24;

    /// <summary>During event mode the indexes are calculated again when the headline value is older than this.</summary>
    [Range(60, 86400)]
    public int IndexIntervalSeconds { get; set; } = 900;
}

/// <summary>How the owner is told about an update.</summary>
public sealed class OwnerNotificationOptions
{
    public NotificationChannelType ChannelType { get; set; } = NotificationChannelType.Telegram;

    [Required(AllowEmptyStrings = false)]
    [MaxLength(64)]
    public string TemplateName { get; set; } = "OwnerGameUpdate";
}
