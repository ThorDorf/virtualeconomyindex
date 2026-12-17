namespace VirtualEconomyIndex.Domain.Distribution;

public sealed class OperationalFlag
{
    public string FlagName { get; set; } = string.Empty;
    public bool IsSet { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;
}
