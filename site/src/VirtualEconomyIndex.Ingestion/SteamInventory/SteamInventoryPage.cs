using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Ingestion.SteamInventory;

/// <summary>One page of the public inventory address, with the fields that are read.</summary>
internal sealed record SteamInventoryPage(
    [property: JsonPropertyName("assets")] IReadOnlyList<SteamInventoryAsset>? Assets,
    [property: JsonPropertyName("descriptions")] IReadOnlyList<SteamInventoryDescription>? Descriptions,
    [property: JsonPropertyName("more_items")] int MoreItems,
    [property: JsonPropertyName("last_assetid")] string? LastAssetIdentifier,
    [property: JsonPropertyName("success")] int Success);

internal sealed record SteamInventoryAsset(
    [property: JsonPropertyName("appid")] int ApplicationIdentifier,
    [property: JsonPropertyName("classid")] string? ClassIdentifier,
    [property: JsonPropertyName("instanceid")] string? InstanceIdentifier,
    [property: JsonPropertyName("amount")] string? Amount);

internal sealed record SteamInventoryDescription(
    [property: JsonPropertyName("classid")] string? ClassIdentifier,
    [property: JsonPropertyName("instanceid")] string? InstanceIdentifier,
    [property: JsonPropertyName("market_hash_name")] string? MarketHashName,
    [property: JsonPropertyName("tradable")] int Tradable,
    [property: JsonPropertyName("marketable")] int Marketable,
    [property: JsonPropertyName("icon_url")] string? Icon = null);
