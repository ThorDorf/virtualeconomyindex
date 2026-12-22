using System.Text.Json;

namespace VirtualEconomyIndex.Ingestion.Connectors.SteamGameCatalogue;

/// <summary>Pure parser of one <c>market/search/render</c> response into catalogue items. Prices are not read here.</summary>
internal static class SteamGameCatalogueResponseParser
{
    private const int ColourLength = 6;

    /// <summary>The length of the column <c>items.name</c>.</summary>
    private const int MaximumNameLength = 200;

    /// <summary>The length of the column <c>item_variants.market_hash_name</c>.</summary>
    private const int MaximumMarketHashNameLength = 255;

    /// <summary>The length of the column <c>items.image_source_url</c>.</summary>
    private const int MaximumImageAddressLength = 500;

    public static async Task<SteamGameCataloguePage> ParseAsync(Stream body, int offset, string imageBaseAddress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(body);

        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken).ConfigureAwait(false);
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("success", out JsonElement success) || success.ValueKind != JsonValueKind.True
            || !root.TryGetProperty("total_count", out JsonElement total) || total.ValueKind != JsonValueKind.Number || !total.TryGetInt32(out int totalCount)
            || !root.TryGetProperty("results", out JsonElement results) || results.ValueKind != JsonValueKind.Array)
        {
            throw new HttpRequestException("The Steam market listing does not report success, a total and results.");
        }

        int rowCount = results.GetArrayLength();
        if (rowCount == 0 && offset < totalCount)
        {
            throw new HttpRequestException("The Steam market listing returned an empty page before the reported total.");
        }

        int skippedRowCount = 0;
        List<SteamGameCatalogueItem> items = [];
        foreach (JsonElement row in results.EnumerateArray())
        {
            if (ToItem(row, imageBaseAddress) is { } item)
            {
                items.Add(item);
            }
            else
            {
                skippedRowCount++;
            }
        }

        int nextOffset = offset + rowCount;
        return new SteamGameCataloguePage(
            [.. items.DistinctBy(item => item.SourceKey, StringComparer.Ordinal)],
            skippedRowCount,
            totalCount,
            nextOffset < totalCount ? nextOffset : null);
    }

    private static SteamGameCatalogueItem? ToItem(JsonElement row, string imageBaseAddress)
    {
        string? marketHashName = ReadText(row, "hash_name");
        if (marketHashName is null || marketHashName.Length > MaximumMarketHashNameLength)
        {
            return null;
        }

        string name = ReadText(row, "name") ?? marketHashName;
        if (name.Length > MaximumNameLength)
        {
            return null;
        }

        JsonElement description = row.TryGetProperty("asset_description", out JsonElement value) ? value : default;
        string? colour = ReadText(description, "name_color");
        string? icon = ReadText(description, "icon_url");
        string? imageAddress = icon is null ? null : imageBaseAddress + icon;
        return new SteamGameCatalogueItem(
            SteamGameCatalogueItem.CreateSourceKey(marketHashName),
            marketHashName,
            name,
            ReadText(description, "type"),
            colour is { Length: ColourLength } && colour.All(char.IsAsciiHexDigit) ? "#" + colour.ToUpperInvariant() : null,
            imageAddress is { Length: <= MaximumImageAddressLength } ? imageAddress : null);
    }

    /// <summary>The text of a property, or null when it is missing, empty or not a string.</summary>
    private static string? ReadText(JsonElement element, string propertyName) =>
        element.ValueKind == JsonValueKind.Object
        && element.TryGetProperty(propertyName, out JsonElement property)
        && property.ValueKind == JsonValueKind.String
        && property.GetString() is { } text
        && !string.IsNullOrWhiteSpace(text)
            ? text
            : null;
}
