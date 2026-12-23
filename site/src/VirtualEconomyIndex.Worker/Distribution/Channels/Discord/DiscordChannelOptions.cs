namespace VirtualEconomyIndex.Worker.Distribution.Channels.Discord;

/// <summary><c>Distribution:Channels:Discord</c>. The address is a login and arrives as an environment variable.</summary>
public sealed class DiscordChannelOptions
{
    public const string SectionName = "Distribution:Channels:Discord";

    /// <summary>The webhook of a channel on our own server.</summary>
    public string WebhookUrl { get; set; } = string.Empty;

    /// <summary>The words that open the page.</summary>
    public string LinkTitle { get; set; } = "See the live price and full graph";
}
