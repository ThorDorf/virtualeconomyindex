using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Worker.Distribution.TelegramBot;

/// <summary>The parts of an update that the bot reads (Telegram Bot API, <c>Update</c>).</summary>
public sealed record TelegramUpdate(
    [property: JsonPropertyName("message")] TelegramMessage? Message,
    [property: JsonPropertyName("inline_query")] TelegramInlineQuery? InlineQuery);

public sealed record TelegramMessage(
    [property: JsonPropertyName("message_id")] long Identifier,
    [property: JsonPropertyName("chat")] TelegramParty Chat,
    [property: JsonPropertyName("from")] TelegramParty? From,
    [property: JsonPropertyName("text")] string? Text);

/// <summary>What a person types behind the name of the bot, in any chat.</summary>
public sealed record TelegramInlineQuery(
    [property: JsonPropertyName("id")] string Identifier,
    [property: JsonPropertyName("from")] TelegramParty From,
    [property: JsonPropertyName("query")] string? Query);

/// <summary>A chat or a person.</summary>
public sealed record TelegramParty([property: JsonPropertyName("id")] long Identifier);
