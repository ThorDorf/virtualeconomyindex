using System.Globalization;
using System.Text.Json;

namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>Reads one line of the Scryfall bulk file (one JSON object per line) into a <see cref="ScryfallCard"/>.</summary>
public static class ScryfallCardLineParser
{
    /// <summary>Parses <paramref name="line"/>.</summary>
    /// <exception cref="FormatException">The line is not one JSON object, or <c>id</c> or <c>name</c> is missing.</exception>
    public static ScryfallCard Parse(string line)
    {
        ArgumentNullException.ThrowIfNull(line);

        try
        {
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new FormatException("A line of the Scryfall bulk file must be one JSON object.");
            }

            // A card with faces (transform, modal, split) may carry mana cost and colours only on its faces.
            JsonElement? firstFace = root.TryGetProperty("card_faces", out var faces)
                && faces.ValueKind == JsonValueKind.Array && faces.GetArrayLength() > 0
                    ? faces[0]
                    : null;

            return new ScryfallCard(
                ReadRequiredString(root, "id"),
                ReadString(root, "oracle_id") ?? string.Empty,
                ReadRequiredString(root, "name"),
                ReadString(root, "lang") ?? string.Empty,
                ReadStrings(root, "games"),
                ReadStrings(root, "finishes"),
                ReadString(root, "layout") ?? string.Empty,
                ReadPrice(root),
                ReadInteger(root, "edhrec_rank"),
                ReadDate(root, "released_at"),
                ReadString(root, "set") ?? string.Empty,
                ReadString(root, "set_name") ?? string.Empty,
                ReadString(root, "set_type") ?? string.Empty,
                ReadString(root, "collector_number") ?? string.Empty,
                ReadString(root, "rarity") ?? string.Empty,
                ReadString(root, "type_line") ?? (firstFace is { } typeFace ? ReadString(typeFace, "type_line") : null) ?? string.Empty,
                ReadString(root, "mana_cost") ?? (firstFace is { } costFace ? ReadString(costFace, "mana_cost") : null),
                root.TryGetProperty("colors", out _) ? ReadStrings(root, "colors") : firstFace is { } colourFace ? ReadStrings(colourFace, "colors") : [],
                ReadInteger(root, "tcgplayer_id"));
        }
        catch (JsonException exception)
        {
            throw new FormatException("A line of the Scryfall bulk file is not valid JSON.", exception);
        }
    }

    private static string ReadRequiredString(JsonElement element, string propertyName) =>
        ReadString(element, propertyName) is { Length: > 0 } value
            ? value
            : throw new FormatException($"A card object of the Scryfall bulk file has no '{propertyName}'.");

    private static string? ReadString(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;

    private static List<string> ReadStrings(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var property) || property.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return property.EnumerateArray()
            .Where(entry => entry.ValueKind == JsonValueKind.String)
            .Select(entry => entry.GetString()!)
            .ToList();
    }

    private static int? ReadInteger(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.Number && property.TryGetInt32(out var value)
            ? value
            : null;

    private static DateOnly? ReadDate(JsonElement element, string propertyName) =>
        ReadString(element, propertyName) is { } text
        && DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

    private static decimal? ReadPrice(JsonElement root) =>
        root.TryGetProperty("prices", out var prices) && prices.ValueKind == JsonValueKind.Object
        && ReadString(prices, "usd") is { } text
        && decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var price)
            ? price
            : null;
}
