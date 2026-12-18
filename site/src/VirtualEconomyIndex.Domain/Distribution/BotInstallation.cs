namespace VirtualEconomyIndex.Domain.Distribution;

public sealed class BotInstallation
{
    public long Identifier { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public BotPlatform Platform { get; set; }
    public string ExternalIdentifier { get; set; } = string.Empty;
    public DateTime InstalledAtUtc { get; set; }
    public DateTime? RemovedAtUtc { get; set; }
    public DateTime LastActiveAtUtc { get; set; }
}
