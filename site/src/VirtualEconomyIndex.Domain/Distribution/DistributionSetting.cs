namespace VirtualEconomyIndex.Domain.Distribution;

/// <summary>A run-time value of the distribution jobs (data model section 2.8). It has no identifier and no creation time.</summary>
public sealed class DistributionSetting
{
    public string SettingName { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public DateTime UpdatedAtUtc { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;
}
