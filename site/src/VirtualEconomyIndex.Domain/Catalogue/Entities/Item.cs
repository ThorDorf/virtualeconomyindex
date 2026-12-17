namespace VirtualEconomyIndex.Domain.Catalogue;

public class Item
{
    public int Identifier { get; set; }

    public short GameIdentifier { get; set; }

    public short ItemClassIdentifier { get; set; }

    public int? CategoryIdentifier { get; set; }

    public short? RarityIdentifier { get; set; }

    public string SourceKey { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? ImageSourceUrl { get; set; }

    public string? ImageFileName { get; set; }

    public DateOnly? ReleasedOn { get; set; }

    public ItemStatus Status { get; set; }

    public int? DefaultVariantIdentifier { get; set; }

    public string? AttributesJson { get; set; }

    public DateTime UpdatedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public Game? Game { get; set; }

    public ItemClass? ItemClass { get; set; }

    public ItemCategory? Category { get; set; }

    public Rarity? Rarity { get; set; }

    public List<ItemVariant> Variants { get; set; } = [];
}
