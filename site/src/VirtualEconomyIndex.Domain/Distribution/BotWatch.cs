namespace VirtualEconomyIndex.Domain.Distribution;

public sealed class BotWatch
{
    public long Identifier { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public BotPlatform Platform { get; set; }
    public string ChatIdentifier { get; set; } = string.Empty;
    public int VariantIdentifier { get; set; }
    public BotWatchConditionType ConditionType { get; set; }
    public decimal ThresholdValue { get; set; }
    public DateTime? LastTriggeredAtUtc { get; set; }
}
