using System.Net;
using System.Text.Json;
using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.History.SteamListingHistory;

/// <summary>
/// Reads the hero and the set of an item out of its description on a listing page (Dota 2). The hero is the tag of the category
/// <c>Hero</c>. The set is a paragraph of coloured lines, its name first and then one line for each part; the paragraphs are
/// separated by empty lines. The styles of an item look the same, so the paragraph counts only when it names the item itself.
/// </summary>
internal static class SteamItemDescriptionReader
{
    private const string HeroCategory = "Hero";
    private const string StylesHeading = "Styles:";

    /// <summary>The name of the set and two parts; a set of one part is only that item.</summary>
    private const int MinimumSetLines = 3;

    public static SourceItemOutfit? ReadOutfit(JsonElement query, string marketHashName)
    {
        if (!query.TryGetProperty("state", out JsonElement state)
            || state.ValueKind != JsonValueKind.Object
            || !state.TryGetProperty("data", out JsonElement data)
            || data.ValueKind != JsonValueKind.Object
            || ReadHero(data) is not { } hero)
        {
            return null;
        }

        List<string>? set = ReadParagraphs(data).Find(lines => lines.Count >= MinimumSetLines && lines[0] != StylesHeading && lines.IndexOf(marketHashName, 1) > 0);
        return new SourceItemOutfit(hero, set?[0], set is null ? [] : [.. set.Skip(1).Distinct(StringComparer.Ordinal)]);
    }

    private static string? ReadHero(JsonElement data) =>
        Elements(data, "tags")
            .Where(tag => Text(tag, "category") == HeroCategory)
            .Select(tag => Text(tag, "localized_tag_name"))
            .FirstOrDefault(name => !string.IsNullOrWhiteSpace(name));

    /// <summary>The coloured lines between two lines without a text or a colour.</summary>
    private static List<List<string>> ReadParagraphs(JsonElement data)
    {
        List<List<string>> paragraphs = [[]];
        foreach (JsonElement line in Elements(data, "descriptions"))
        {
            string? text = WebUtility.HtmlDecode(Text(line, "value"))?.Trim();
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(Text(line, "color")))
            {
                paragraphs.Add([]);
            }
            else
            {
                paragraphs[^1].Add(text);
            }
        }

        return paragraphs;
    }

    private static IEnumerable<JsonElement> Elements(JsonElement data, string name) =>
        data.TryGetProperty(name, out JsonElement array) && array.ValueKind == JsonValueKind.Array
            ? array.EnumerateArray().Where(element => element.ValueKind == JsonValueKind.Object)
            : [];

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
