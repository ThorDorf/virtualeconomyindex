namespace VirtualEconomyIndex.Domain.Catalogue;

public class ItemCategory
{
    public int Identifier { get; set; }

    public short GameIdentifier { get; set; }

    public int? ParentCategoryIdentifier { get; set; }

    public short? ItemClassIdentifier { get; set; }

    public string Path { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int ItemCount { get; set; }

    public short SortOrder { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public ItemCategory? ParentCategory { get; set; }
}
