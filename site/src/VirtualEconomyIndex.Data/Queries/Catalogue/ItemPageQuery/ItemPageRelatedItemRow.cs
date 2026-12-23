namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A related item candidate; <see cref="Group"/> says which rule found it (see <see cref="ItemPageQuery"/>).</summary>
internal sealed class ItemPageRelatedItemRow
{
    public ItemPageRelatedItemGroup Group { get; init; }

    public int Identifier { get; init; }

    public string SourceKey { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Slug { get; init; } = string.Empty;

    public string? ImageSourceUrl { get; init; }

    public string? ImageFileName { get; init; }

    public decimal? ReferencePrice { get; init; }

    public DateTime? CalculatedAtUtc { get; init; }

    public decimal? ChangePercent7Days { get; init; }

    public string? RarityName { get; init; }

    public string? AttributesJson { get; init; }
}
