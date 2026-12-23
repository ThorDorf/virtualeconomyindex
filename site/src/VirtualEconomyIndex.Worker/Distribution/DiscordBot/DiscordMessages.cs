using System.Text.Json;
using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Worker.Distribution.DiscordBot;

/// <summary>The answers of Discord's interactions interface. The names of the members become its field names.</summary>
public static class DiscordMessages
{
    private const int Pong = 1;
    private const int Message = 4;
    private const int Suggestions = 8;
    private const int OnlyForTheMember = 1 << 6;

    public static JsonSerializerOptions Json { get; } = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static DiscordAnswer PongAnswer { get; } = new(Pong, null);

    /// <summary>A line that only the member who used the command sees.</summary>
    public static DiscordAnswer Private(string text) => new(Message, new DiscordAnswerData(Content: text, Flags: OnlyForTheMember, AllowedMentions: DiscordAllowedMentions.None));

    public static DiscordAnswer Embed(DiscordEmbed embed) => new(Message, new DiscordAnswerData(Embeds: [embed], AllowedMentions: DiscordAllowedMentions.None));

    public static DiscordAnswer Suggest(IReadOnlyList<DiscordChoice> choices) => new(Suggestions, new DiscordAnswerData(Choices: choices));
}

public sealed record DiscordAnswer(int Type, DiscordAnswerData? Data);

public sealed record DiscordAnswerData(
    string? Content = null,
    int? Flags = null,
    IReadOnlyList<DiscordEmbed>? Embeds = null,
    IReadOnlyList<DiscordChoice>? Choices = null,
    DiscordAllowedMentions? AllowedMentions = null);

/// <summary>An empty list: an answer never notifies anyone.</summary>
public sealed record DiscordAllowedMentions(IReadOnlyList<string> Parse)
{
    public static DiscordAllowedMentions None { get; } = new([]);
}

public sealed record DiscordEmbed(
    string Title,
    string Url,
    string Description,
    int Color,
    IReadOnlyList<DiscordEmbedField>? Fields,
    DiscordEmbedImage? Image,
    DiscordEmbedFooter Footer,
    DateTime? Timestamp);

public sealed record DiscordEmbedField(string Name, string Value);

public sealed record DiscordEmbedImage(string Url);

public sealed record DiscordEmbedFooter(string Text);

/// <summary>One suggestion; name and value hold at most 100 characters each.</summary>
public sealed record DiscordChoice(string Name, string Value);

/// <summary>A command as it is registered with Discord.</summary>
public sealed record DiscordCommandDefinition(
    string Name,
    string Description,
    IReadOnlyList<int> IntegrationTypes,
    IReadOnlyList<int> Contexts,
    IReadOnlyList<DiscordCommandOption> Options);

public sealed record DiscordCommandOption(int Type, string Name, string Description, bool Required, bool Autocomplete, int MaxLength);
