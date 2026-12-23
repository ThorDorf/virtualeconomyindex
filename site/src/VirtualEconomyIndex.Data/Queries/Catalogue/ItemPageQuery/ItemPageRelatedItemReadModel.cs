namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A related item card; <see cref="ReferencePrice"/> and <see cref="ChangePercent7Days"/> are those of its default variant, <c>null</c> when it has none.</summary>
public sealed record ItemPageRelatedItemReadModel(
    ItemPageRelatedItemGroup Group,
    int Identifier,
    string Name,
    string Slug,
    string? ImageSourceUrl,
    string? ImageFileName,
    PriceReadModel? ReferencePrice,
    decimal? ChangePercent7Days,
    string? RarityName)
{
    /// <summary>The <c>items.attributes</c> of the item, from which a trading card is drawn.</summary>
    public string? AttributesJson { get; init; }
}
