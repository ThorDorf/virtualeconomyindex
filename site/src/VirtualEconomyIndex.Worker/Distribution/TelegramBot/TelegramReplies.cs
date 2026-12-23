using System.Text.Json;
using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Worker.Distribution.TelegramBot;

/// <summary>The answer to an update is itself a call of the Bot API, so the bot never has to call back.</summary>
public abstract record TelegramReply(string Method)
{
    public static JsonSerializerOptions Json { get; } = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
}

public sealed record TelegramMessageReply(long ChatId, string Text, TelegramReplyParameters ReplyParameters, TelegramLinkPreview LinkPreviewOptions)
    : TelegramReply("sendMessage")
{
    public string ParseMode { get; } = TelegramMessageContent.Html;
}

public sealed record TelegramReplyParameters(long MessageId)
{
    /// <summary>The question may be gone already.</summary>
    public bool AllowSendingWithoutReply { get; } = true;
}

public sealed record TelegramInlineReply(string InlineQueryId, IReadOnlyList<TelegramInlineResult> Results, int CacheTime)
    : TelegramReply("answerInlineQuery");

public sealed record TelegramInlineResult(string Id, string Title, string Description, TelegramMessageContent InputMessageContent)
{
    public string Type { get; } = "article";
}

public sealed record TelegramMessageContent(string MessageText, TelegramLinkPreview LinkPreviewOptions)
{
    internal const string Html = "HTML";

    public string ParseMode { get; } = Html;
}

/// <summary>The picture of the page, shown large below the text.</summary>
public sealed record TelegramLinkPreview(string? Url, bool IsDisabled)
{
    public bool PreferLargeMedia => !IsDisabled;
}
