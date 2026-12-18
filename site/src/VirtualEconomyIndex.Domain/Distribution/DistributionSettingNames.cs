namespace VirtualEconomyIndex.Domain.Distribution;

/// <summary>The names of the rows of <c>distribution_settings</c> (data model section 2.8).</summary>
public static class DistributionSettingNames
{
    public const string EventMode = "EventMode";
    public const string EventModeStartedAtUtc = "EventModeStartedAtUtc";
    public const string ControlBotUpdateOffset = "ControlBotUpdateOffset";
    public const string TelegramBotUpdateOffset = "TelegramBotUpdateOffset";
    public const string AllTimeHighOrLowLastHour = "AllTimeHighOrLowLastHour";
}
