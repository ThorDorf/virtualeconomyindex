using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

// The shapes of the ByMykel CSGO-API files, reduced to the fields we use. Unknown fields are ignored.

internal sealed class RawNamedReference
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("image")]
    public string? Image { get; set; }
}

internal sealed class RawSkin
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("weapon")]
    public RawNamedReference? Weapon { get; set; }

    [JsonPropertyName("category")]
    public RawNamedReference? Category { get; set; }

    [JsonPropertyName("pattern")]
    public RawNamedReference? Pattern { get; set; }

    [JsonPropertyName("rarity")]
    public RawNamedReference? Rarity { get; set; }

    [JsonPropertyName("min_float")]
    public decimal? MinimumFloat { get; set; }

    [JsonPropertyName("max_float")]
    public decimal? MaximumFloat { get; set; }

    [JsonPropertyName("stattrak")]
    public bool HasStatTrak { get; set; }

    [JsonPropertyName("souvenir")]
    public bool HasSouvenir { get; set; }

    [JsonPropertyName("image")]
    public string? Image { get; set; }

    [JsonPropertyName("collections")]
    public List<RawNamedReference?>? Collections { get; set; }

    [JsonPropertyName("crates")]
    public List<RawNamedReference?>? Crates { get; set; }
}

internal sealed class RawVariant
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("skin_id")]
    public string? SkinId { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("market_hash_name")]
    public string? MarketHashName { get; set; }

    [JsonPropertyName("wear")]
    public RawNamedReference? Wear { get; set; }

    [JsonPropertyName("stattrak")]
    public bool IsStatTrak { get; set; }

    [JsonPropertyName("souvenir")]
    public bool IsSouvenir { get; set; }

    [JsonPropertyName("genuine")]
    public bool IsGenuine { get; set; }

    [JsonPropertyName("phase")]
    public string? Phase { get; set; }

    [JsonPropertyName("min_float")]
    public decimal? MinimumFloat { get; set; }

    [JsonPropertyName("max_float")]
    public decimal? MaximumFloat { get; set; }

    [JsonPropertyName("image")]
    public string? Image { get; set; }
}

internal sealed class RawCrate
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("market_hash_name")]
    public string? MarketHashName { get; set; }

    [JsonPropertyName("first_sale_date")]
    public string? FirstSaleDate { get; set; }

    [JsonPropertyName("rarity")]
    public RawNamedReference? Rarity { get; set; }

    [JsonPropertyName("image")]
    public string? Image { get; set; }

    [JsonPropertyName("contains")]
    public List<RawContent?>? Contains { get; set; }

    [JsonPropertyName("contains_rare")]
    public List<RawContent?>? ContainsRare { get; set; }
}

internal sealed class RawContent
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("rarity")]
    public RawNamedReference? Rarity { get; set; }
}

internal sealed class RawCollection
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("release_date")]
    public string? ReleaseDate { get; set; }

    [JsonPropertyName("image")]
    public string? Image { get; set; }

    [JsonPropertyName("crates")]
    public List<RawNamedReference?>? Crates { get; set; }

    [JsonPropertyName("contains")]
    public List<RawContent?>? Contains { get; set; }
}

internal sealed class RawSimpleItem
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("market_hash_name")]
    public string? MarketHashName { get; set; }

    [JsonPropertyName("rarity")]
    public RawNamedReference? Rarity { get; set; }

    [JsonPropertyName("image")]
    public string? Image { get; set; }

    [JsonPropertyName("collections")]
    public List<RawNamedReference?>? Collections { get; set; }

    [JsonPropertyName("crates")]
    public List<RawNamedReference?>? Crates { get; set; }
}
