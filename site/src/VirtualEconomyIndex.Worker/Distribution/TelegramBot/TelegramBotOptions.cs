using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Distribution.TelegramBot;

/// <summary>
/// The section <c>Distribution:TelegramBot</c>: the bot that answers prices in any chat. It is the bot that also posts in our
/// channel, so its token is <c>Distribution:Channels:Telegram:BotToken</c>.
/// </summary>
public sealed class TelegramBotOptions
{
    public const string SectionName = "Distribution:TelegramBot";

    public bool Enabled { get; set; }

    /// <summary>Of one person, in all chats together. Telegram asks again while a name is typed.</summary>
    [Range(1, 10000)]
    public int RequestsPerPersonPerMinute { get; set; } = 90;

    [Range(100, 10000)]
    public int ReplyDeadlineMilliseconds { get; set; } = 5000;

    /// <summary>The items in the list that opens while a name is typed. Each needs its price read.</summary>
    [Range(1, 25)]
    public int MaximumSuggestions { get; set; } = 6;

    /// <summary>Telegram gives the same list again for this long.</summary>
    [Range(0, 3600)]
    public int SuggestionCacheSeconds { get; set; } = 120;
}
