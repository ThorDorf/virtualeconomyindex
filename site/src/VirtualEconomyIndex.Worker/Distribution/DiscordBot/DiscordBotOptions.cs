using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Distribution.DiscordBot;

/// <summary>The section <c>Distribution:DiscordBot</c>: the bot other servers can add. Its three keys arrive as environment variables.</summary>
public sealed class DiscordBotOptions
{
    public const string SectionName = "Distribution:DiscordBot";

    /// <summary>False: the endpoint answers 404 and no command is registered.</summary>
    public bool Enabled { get; set; }

    public string ApplicationIdentifier { get; set; } = string.Empty;

    /// <summary>The public key of the application, 64 hexadecimal characters; every request of Discord is checked with it.</summary>
    public string PublicKey { get; set; } = string.Empty;

    public string BotToken { get; set; } = string.Empty;

    [Range(1, 1000)]
    public int CommandsPerServerPerMinute { get; set; } = 30;

    /// <summary>Discord asks for suggestions while a member types, so this limit is higher.</summary>
    [Range(1, 10000)]
    public int SuggestionsPerServerPerMinute { get; set; } = 240;

    /// <summary>Discord gives an answer three seconds.</summary>
    [Range(100, 2900)]
    public int ReplyDeadlineMilliseconds { get; set; } = 2500;

    /// <summary>A signed request older than this is refused, so that nobody can send it a second time.</summary>
    [Range(10, 3600)]
    public int MaximumRequestAgeSeconds { get; set; } = 300;

    [Range(1, 20)]
    public int MaximumMarketplaces { get; set; } = 5;

    public bool IsConfigured => Enabled && PublicKey.Length > 0;
}
