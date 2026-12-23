using System.Text.Json;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.Waxpeer;

internal sealed class WaxpeerItemClient(IHttpClientFactory httpClientFactory, IOptionsMonitor<ConnectorOptions> connectorOptions) : IWaxpeerItemClient
{
    public async Task<IReadOnlyList<WaxpeerItem>> GetItemsAsync(string gameSlug, CancellationToken cancellationToken)
    {
        string gameKey = connectorOptions.Get(WaxpeerConnector.StaticConnectorName).Games[gameSlug].SourceGameKey;
        using HttpClient client = httpClientFactory.CreateClient(WaxpeerConnector.StaticConnectorName);
        await using Stream body = await client.GetStreamAsync(new Uri($"v1/prices?game={Uri.EscapeDataString(gameKey)}", UriKind.Relative), cancellationToken);
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        return Read(document.RootElement);
    }

    internal static IReadOnlyList<WaxpeerItem> Read(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("success", out JsonElement success) || success.ValueKind != JsonValueKind.True
            || !root.TryGetProperty("items", out JsonElement items) || items.ValueKind != JsonValueKind.Array)
        {
            throw new HttpRequestException("The Waxpeer price list reported success as false or has no items.");
        }

        return [.. items.EnumerateArray()
            .Where(item => item.ValueKind == JsonValueKind.Object)
            .Select(item => new WaxpeerItem(ReadText(item, "name") ?? string.Empty, ReadText(item, "type"), ReadText(item, "img"), ReadText(item, "rarity")))
            .Where(item => item.MarketHashName.Length > 0)
            .DistinctBy(item => item.MarketHashName, StringComparer.Ordinal)];
    }

    private static string? ReadText(JsonElement item, string propertyName) =>
        item.TryGetProperty(propertyName, out JsonElement value) && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString())
            ? value.GetString()
            : null;
}
