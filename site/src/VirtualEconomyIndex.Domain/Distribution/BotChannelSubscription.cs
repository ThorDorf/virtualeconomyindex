namespace VirtualEconomyIndex.Domain.Distribution;

public sealed class BotChannelSubscription
{
    public long Identifier { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public BotPlatform Platform { get; set; }
    public string ServerIdentifier { get; set; } = string.Empty;
    public string ChannelIdentifier { get; set; } = string.Empty;
    public BotSubscriptionType SubscriptionType { get; set; }
    public string CreatedByIdentifier { get; set; } = string.Empty;
    public long? LastDeliveredPostIdentifier { get; set; }
}
