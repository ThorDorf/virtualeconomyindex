namespace VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

/// <summary>
/// One record of <c>skins_not_grouped.json</c>: one wear (and StatTrak or Souvenir flavour) of a skin. A null
/// <see cref="MarketHashName"/> means the record is catalogue-only.
/// </summary>
public sealed record CatalogueVariant(
    string SourceKey,
    string SkinSourceKey,
    string Name,
    string? MarketHashName,
    string? ExteriorName,
    bool IsStatTrak,
    bool IsSouvenir,
    bool IsGenuine,
    string? PhaseName,
    decimal? MinimumFloat,
    decimal? MaximumFloat,
    string? ImageUrl);
