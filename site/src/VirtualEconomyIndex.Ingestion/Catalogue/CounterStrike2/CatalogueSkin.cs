namespace VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

/// <summary>One record of <c>skins.json</c>: the canonical item (one per skin, not per wear).</summary>
public sealed record CatalogueSkin(
    string SourceKey,
    string Name,
    string? WeaponSourceKey,
    string? WeaponName,
    string? CategorySourceKey,
    string? CategoryName,
    string? PatternName,
    string? RarityKey,
    string? RarityName,
    decimal? MinimumFloat,
    decimal? MaximumFloat,
    bool HasStatTrak,
    bool HasSouvenir,
    string? ImageUrl,
    IReadOnlyList<string> CollectionSourceKeys,
    IReadOnlyList<string> ContainerSourceKeys);
