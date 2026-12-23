using System.Text.Json;

namespace VirtualEconomyIndex.Worker.Distribution.DiscordBot;

/// <summary>What Discord sends when a member uses a command or types in one of its fields.</summary>
/// <param name="Type">One of <see cref="Ping"/>, <see cref="Command"/> and <see cref="Suggestions"/>.</param>
/// <param name="CommandName">The name of the command, empty for a ping.</param>
/// <param name="Text">The text of the first field, empty when there is none.</param>
/// <param name="LimitKey">The server, or the member outside a server; the limits count by it.</param>
/// <param name="InstalledServer">The server that added the bot, or null when a member brought the bot along.</param>
public sealed record DiscordInteraction(int Type, string CommandName, string Text, string LimitKey, string? InstalledServer)
{
    public const int Ping = 1;
    public const int Command = 2;
    public const int Suggestions = 4;

    /// <summary>Reads the body of a request whose signature is valid.</summary>
    public static DiscordInteraction Read(ReadOnlyMemory<byte> body)
    {
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        var server = TextOf(root, "guild_id");
        var member = root.TryGetProperty("member", out var found) ? found : root;
        var user = member.TryGetProperty("user", out var foundUser) ? TextOf(foundUser, "id") : null;
        var isInstalledOnServer = root.TryGetProperty("authorizing_integration_owners", out var owners)
            && owners.ValueKind == JsonValueKind.Object
            && owners.TryGetProperty("0", out _);
        var name = string.Empty;
        var text = string.Empty;
        if (root.TryGetProperty("data", out var data))
        {
            name = TextOf(data, "name") ?? string.Empty;
            if (data.TryGetProperty("options", out var options) && options.GetArrayLength() > 0)
            {
                text = TextOf(options[0], "value") ?? string.Empty;
            }
        }

        return new DiscordInteraction(root.GetProperty("type").GetInt32(), name, text, server ?? user ?? string.Empty, isInstalledOnServer ? server : null);
    }

    private static string? TextOf(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
