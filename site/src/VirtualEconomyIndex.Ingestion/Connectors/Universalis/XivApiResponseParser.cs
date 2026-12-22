using System.Text.Json;

namespace VirtualEconomyIndex.Ingestion.Connectors.Universalis;

/// <summary>Reads a page of the item sheet of XIVAPI. Pure: a stream in, records out.</summary>
internal static class XivApiResponseParser
{
    /// <summary>The items of the page that have a name and a market board category, and the last row of the page, or null for a page without rows.</summary>
    public static async Task<(IReadOnlyList<UniversalisItem> Items, int? LastRow)> ParseItemsAsync(Stream body, CancellationToken cancellationToken)
    {
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        if (document.RootElement.ValueKind != JsonValueKind.Object || Child(document.RootElement, "rows") is not { ValueKind: JsonValueKind.Array } rows)
        {
            throw new HttpRequestException("The XIVAPI item sheet has no rows array.");
        }

        List<UniversalisItem> items = [];
        int? lastRow = null;
        foreach (JsonElement row in rows.EnumerateArray())
        {
            if (ReadInteger(row, "row_id") is not { } identifier)
            {
                continue;
            }

            lastRow = identifier;
            JsonElement? fields = Child(row, "fields");
            JsonElement? category = Child(Child(fields, "ItemSearchCategory"), "fields");
            if (ReadText(fields, "Name") is { } name && ReadText(category, "Name") is { } categoryName && ReadInteger(category, "Category") is { } group and > 0)
            {
                items.Add(new UniversalisItem(
                    identifier,
                    name,
                    categoryName,
                    group,
                    Child(fields, "CanBeHq") is { ValueKind: JsonValueKind.True },
                    ReadInteger(fields, "LevelItem@as(raw)")));
            }
        }

        return (items, lastRow);
    }

    private static JsonElement? Child(JsonElement? parent, string name) =>
        parent is { ValueKind: JsonValueKind.Object } element && element.TryGetProperty(name, out JsonElement value) ? value : null;

    private static string? ReadText(JsonElement? parent, string name) =>
        Child(parent, name) is { ValueKind: JsonValueKind.String } value && !string.IsNullOrWhiteSpace(value.GetString()) ? value.GetString()!.Trim() : null;

    private static int? ReadInteger(JsonElement? parent, string name) =>
        Child(parent, name) is { ValueKind: JsonValueKind.Number } value && value.TryGetInt32(out int number) ? number : null;
}
