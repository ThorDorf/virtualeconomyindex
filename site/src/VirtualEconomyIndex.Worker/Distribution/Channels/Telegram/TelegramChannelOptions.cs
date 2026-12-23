namespace VirtualEconomyIndex.Worker.Distribution.Channels.Telegram;

/// <summary><c>Distribution:Channels:Telegram</c>. The token arrives as an environment variable.</summary>
public sealed class TelegramChannelOptions
{
    public const string SectionName = "Distribution:Channels:Telegram";

    public Uri ServiceUrl { get; set; } = new("https://api.telegram.org/");

    public string BotToken { get; set; } = string.Empty;

    /// <summary>The public name of the channel, such as <c>@virtualeconomyindex</c>.</summary>
    public string ChannelIdentifier { get; set; } = string.Empty;

    /// <summary>The words that open the page.</summary>
    public string LinkTitle { get; set; } = "See the live price and full graph";
}
